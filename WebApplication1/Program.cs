using System.Text;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Middleware;
using WebApplication1.Options;
using WebApplication1.Services;

namespace WebApplication1
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddOptions<JwtOptions>()
                .BindConfiguration(JwtOptions.SectionName)
                .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer), "Jwt:Issuer is required.")
                .Validate(options => !string.IsNullOrWhiteSpace(options.Audience), "Jwt:Audience is required.")
                .Validate(options => Encoding.UTF8.GetByteCount(options.SigningKey) >= 32,
                    "Jwt:SigningKey must contain at least 32 UTF-8 bytes.")
                .Validate(options => options.AccessTokenMinutes is > 0 and <= 60,
                    "Jwt:AccessTokenMinutes must be between 1 and 60.")
                .Validate(options => options.RefreshTokenDays is > 0 and <= 30,
                    "Jwt:RefreshTokenDays must be between 1 and 30.")
                .ValidateOnStart();

            builder.Services.AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

            builder.Services.AddDbContext<panzioDbContext>(options =>
                options.UseSqlite(builder.Configuration.GetConnectionString("DefaultDatabase")));
            builder.Services.AddIdentityCore<ApplicationUser>(options =>
                {
                    options.User.RequireUniqueEmail = true;
                    options.Password.RequiredLength = 12;
                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireNonAlphanumeric = true;
                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                })
                .AddRoles<IdentityRole<int>>()
                .AddEntityFrameworkStores<panzioDbContext>()
                .AddSignInManager()
                .AddDefaultTokenProviders();

            var jwtSettings = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
            if (Encoding.UTF8.GetByteCount(jwtSettings.SigningKey) < 32)
                throw new InvalidOperationException("Set Jwt:SigningKey to at least 32 UTF-8 bytes using user secrets or an environment variable.");

            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = true;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtSettings.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwtSettings.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromSeconds(30),
                        NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
                        RoleClaimType = System.Security.Claims.ClaimTypes.Role
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            if (context.Request.Cookies.TryGetValue("panzio_access", out var accessToken))
                                context.Token = accessToken;
                            return Task.CompletedTask;
                        },
                        OnTokenValidated = async context =>
                        {
                            var userManager = context.HttpContext.RequestServices
                                .GetRequiredService<UserManager<ApplicationUser>>();
                            var principal = context.Principal!;
                            var user = await userManager.GetUserAsync(principal);
                            var tokenStamp = principal.FindFirst("security_stamp")?.Value;
                            if (user is null ||
                                await userManager.IsLockedOutAsync(user) ||
                                !string.Equals(tokenStamp, user.SecurityStamp, StringComparison.Ordinal))
                            {
                                context.Fail("The account is no longer valid.");
                                return;
                            }

                            var tokenRoles = principal.FindAll(System.Security.Claims.ClaimTypes.Role)
                                .Select(claim => claim.Value)
                                .ToHashSet(StringComparer.Ordinal);
                            var currentRoles = (await userManager.GetRolesAsync(user))
                                .ToHashSet(StringComparer.Ordinal);
                            if (!tokenRoles.SetEquals(currentRoles))
                                context.Fail("The account roles have changed.");
                        }
                    };
                });
            builder.Services.AddAuthorization(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });
            builder.Services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-CSRF-TOKEN";
                options.Cookie.Name = "panzio_antiforgery";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.None;
            });
            builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
            {
                var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
                policy.WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            }));
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy("auth-login", context =>
                    System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
                        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                        {
                            AutoReplenishment = true,
                            PermitLimit = 5,
                            QueueLimit = 0,
                            Window = TimeSpan.FromMinutes(15)
                        }));
            });
            builder.Services.AddProblemDetails();
            builder.Services.AddScoped<ITokenService, JwtTokenService>();
            builder.Services.AddOpenApi();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi().AllowAnonymous();
                app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Panzió API v1"));
            }

            app.UseExceptionHandler();
            app.UseStatusCodePages();
            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseCors("Frontend");
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseMiddleware<CsrfProtectionMiddleware>();
            app.UseAuthorization();

            app.MapControllers();

            using (var scope = app.Services.CreateScope())
            {
                await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
            }

            app.Run();
        }
    }
}

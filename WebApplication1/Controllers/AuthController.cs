using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;
using WebApplication1.Options;
using WebApplication1.Services;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    panzioDbContext context,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ITokenService tokenService,
    IAntiforgery antiforgery,
    IOptions<JwtOptions> jwtOptions) : ControllerBase
{
    private const string AccessCookieName = "panzio_access";
    private const string RefreshCookieName = "panzio_refresh";

    [AllowAnonymous]
    [HttpGet("csrf")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public ActionResult<CsrfTokenResponse> GetCsrfToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new CsrfTokenResponse(tokens.RequestToken!));
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (await userManager.FindByEmailAsync(request.Email) is not null)
            return Conflict("Ezzel az e-mail címmel már regisztráltak.");

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            PhoneNumber = request.PhoneNumber
        };
        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return BadRequest(CreateIdentityValidationProblem(createResult));

        var roleResult = await userManager.AddToRoleAsync(user, "Guest");
        if (!roleResult.Succeeded)
            return BadRequest(CreateIdentityValidationProblem(roleResult));

        var guest = await context.Guests.FirstOrDefaultAsync(
            existing => EF.Functions.Collate(existing.Email, "NOCASE") == request.Email,
            cancellationToken);

        if (guest is not null && guest.UserId.HasValue)
            return Conflict("Ehhez a vendégrekordhoz már tartozik felhasználói fiók.");

        if (guest is null)
        {
            guest = new Guest
            {
                Name = request.Name,
                Email = request.Email,
                PhoneNumber = request.PhoneNumber,
                RegisteredAt = DateOnly.FromDateTime(DateTime.Today)
            };
            context.Guests.Add(guest);
        }
        else
        {
            guest.Name = request.Name;
            guest.Email = request.Email;
            guest.PhoneNumber = request.PhoneNumber;
        }

        guest.User = user;
        await context.SaveChangesAsync(cancellationToken);

        var refreshToken = await CreateRefreshSessionAsync(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        SetAuthCookies(user, new[] { "Guest" }, refreshToken.Token, refreshToken.ExpiresAt);
        return CreatedAtAction(nameof(Me), new { }, await CreateUserResponseAsync(user, cancellationToken));
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "A bejelentkezés sikertelen." });

        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);
        if (!signInResult.Succeeded)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "A bejelentkezés sikertelen." });

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count == 0)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "A bejelentkezés sikertelen." });

        var refreshToken = await CreateRefreshSessionAsync(user, cancellationToken);
        SetAuthCookies(user, roles, refreshToken.Token, refreshToken.ExpiresAt);
        return Ok(await CreateUserResponseAsync(user, cancellationToken));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        var token = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrEmpty(token))
        {
            ClearAuthCookies();
            return Unauthorized();
        }

        var tokenHash = tokenService.HashRefreshToken(token);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var storedToken = await context.RefreshTokens
            .Include(refreshToken => refreshToken.User)
            .FirstOrDefaultAsync(refreshToken => refreshToken.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null)
        {
            ClearAuthCookies();
            return Unauthorized();
        }

        var now = DateTimeOffset.UtcNow;
        if (storedToken.RevokedAt.HasValue)
        {
            await RevokeActiveRefreshTokensAsync(storedToken.UserId, now, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            ClearAuthCookies();
            return Unauthorized();
        }

        if (storedToken.ExpiresAt <= now || await userManager.IsLockedOutAsync(storedToken.User))
        {
            storedToken.RevokedAt = now;
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            ClearAuthCookies();
            return Unauthorized();
        }

        var nextToken = tokenService.CreateRefreshToken();
        var nextTokenHash = tokenService.HashRefreshToken(nextToken);
        storedToken.RevokedAt = now;
        storedToken.ReplacedByTokenHash = nextTokenHash;
        var nextRefreshToken = new RefreshToken
        {
            UserId = storedToken.UserId,
            TokenHash = nextTokenHash,
            CreatedAt = now,
            ExpiresAt = now.AddDays(jwtOptions.Value.RefreshTokenDays)
        };
        context.RefreshTokens.Add(nextRefreshToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var roles = await userManager.GetRolesAsync(storedToken.User);
        if (roles.Count == 0)
        {
            ClearAuthCookies();
            return Unauthorized();
        }

        SetAuthCookies(storedToken.User, roles, nextToken, nextRefreshToken.ExpiresAt);
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var token = Request.Cookies[RefreshCookieName];
        if (!string.IsNullOrEmpty(token))
        {
            var tokenHash = tokenService.HashRefreshToken(token);
            var storedToken = await context.RefreshTokens
                .FirstOrDefaultAsync(refreshToken => refreshToken.TokenHash == tokenHash, cancellationToken);
            if (storedToken is not null && !storedToken.RevokedAt.HasValue)
            {
                storedToken.RevokedAt = DateTimeOffset.UtcNow;
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        ClearAuthCookies();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me(CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        return user is null
            ? Unauthorized()
            : Ok(await CreateUserResponseAsync(user, cancellationToken));
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<ActionResult<UserResponse>> UpdateProfile(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Unauthorized();

        var guest = await context.Guests.FirstOrDefaultAsync(
            existing => existing.UserId == user.Id,
            cancellationToken);
        if (guest is not null && await context.Guests.AnyAsync(
                existing => existing.UserId != user.Id &&
                            EF.Functions.Collate(existing.Email, "NOCASE") == request.Email,
                cancellationToken))
            return Conflict("Ezzel az e-mail címmel már regisztráltak.");

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var emailResult = await userManager.SetEmailAsync(user, request.Email);
        if (!emailResult.Succeeded)
            return BadRequest(CreateIdentityValidationProblem(emailResult));

        var userNameResult = await userManager.SetUserNameAsync(user, request.Email);
        if (!userNameResult.Succeeded)
            return BadRequest(CreateIdentityValidationProblem(userNameResult));

        var phoneResult = await userManager.SetPhoneNumberAsync(user, request.PhoneNumber);
        if (!phoneResult.Succeeded)
            return BadRequest(CreateIdentityValidationProblem(phoneResult));

        if (guest is not null)
        {
            guest.Name = request.Name;
            guest.Email = request.Email;
            guest.PhoneNumber = request.PhoneNumber;
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        var roles = await userManager.GetRolesAsync(user);
        SetAccessCookie(user, roles);
        return Ok(await CreateUserResponseAsync(user, cancellationToken));
    }

    [Authorize]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Unauthorized();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(CreateIdentityValidationProblem(result));

        await RevokeActiveRefreshTokensAsync(user.Id, DateTimeOffset.UtcNow, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        ClearAuthCookies();
        return NoContent();
    }

    private async Task<(string Token, DateTimeOffset ExpiresAt)> CreateRefreshSessionAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var token = tokenService.CreateRefreshToken();
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddDays(jwtOptions.Value.RefreshTokenDays);
        context.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenService.HashRefreshToken(token),
            CreatedAt = now,
            ExpiresAt = expiresAt
        });
        await context.SaveChangesAsync(cancellationToken);
        return (token, expiresAt);
    }

    private async Task RevokeActiveRefreshTokensAsync(
        int userId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken)
    {
        var activeTokens = await context.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
            token.RevokedAt = revokedAt;
    }

    private async Task<UserResponse> CreateUserResponseAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var guest = await context.Guests
            .Where(existing => existing.UserId == user.Id)
            .Select(existing => new { existing.Id, existing.Name, existing.PhoneNumber })
            .FirstOrDefaultAsync(cancellationToken);
        var roles = await userManager.GetRolesAsync(user);
        return new UserResponse(
            user.Id,
            user.Email ?? string.Empty,
            guest?.Name ?? user.UserName ?? string.Empty,
            guest?.PhoneNumber ?? user.PhoneNumber,
            guest?.Id,
            roles.ToArray());
    }

    private void SetAuthCookies(
        ApplicationUser user,
        IEnumerable<string> roles,
        string refreshToken,
        DateTimeOffset refreshExpiresAt)
    {
        SetAccessCookie(user, roles);
        Response.Cookies.Append(RefreshCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/api/auth",
            Expires = refreshExpiresAt
        });
    }

    private void SetAccessCookie(ApplicationUser user, IEnumerable<string> roles)
    {
        var accessToken = tokenService.CreateAccessToken(user, roles);
        Response.Cookies.Append(AccessCookieName, accessToken.Token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/",
            Expires = accessToken.ExpiresAt
        });
    }

    private void ClearAuthCookies()
    {
        var options = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/"
        };
        Response.Cookies.Delete(AccessCookieName, options);
        options.Path = "/api/auth";
        Response.Cookies.Delete(RefreshCookieName, options);
    }

    private static ValidationProblemDetails CreateIdentityValidationProblem(IdentityResult result)
    {
        return new ValidationProblemDetails(result.Errors
            .GroupBy(error => error.Code)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray()))
        {
            Status = StatusCodes.Status400BadRequest
        };
    }
}

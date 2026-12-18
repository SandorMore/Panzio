using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace WebApplication1.Middleware;

public sealed class CsrfProtectionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery, IProblemDetailsService problemDetails)
    {
        var isUnsafeMethod = HttpMethods.IsPost(context.Request.Method) ||
                             HttpMethods.IsPut(context.Request.Method) ||
                             HttpMethods.IsPatch(context.Request.Method) ||
                             HttpMethods.IsDelete(context.Request.Method);
        if (isUnsafeMethod && context.Request.Path.StartsWithSegments("/api"))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await problemDetails.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "A kérés CSRF-tokenje hiányzik vagy érvénytelen."
                    }
                });
                return;
            }
        }

        await next(context);
    }
}

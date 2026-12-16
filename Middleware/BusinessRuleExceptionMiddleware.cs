using Clinic.Api.Exceptions;

namespace Clinic.Api.Middleware;

public sealed class BusinessRuleExceptionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (BusinessRuleException exception)
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Business rule violation",
                status = StatusCodes.Status409Conflict,
                detail = exception.Message
            });
        }
        catch (AccessDeniedException exception)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Forbidden",
                status = StatusCodes.Status403Forbidden,
                detail = exception.Message
            });
        }
    }
}

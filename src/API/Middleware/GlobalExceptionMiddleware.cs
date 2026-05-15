using FluentValidation;
using System.Net;
using System.Text.Json;

namespace CleanArchWithCQRS.API.Middleware;

/// <summary>
/// Centralized error handling — converts exceptions to consistent RFC 7807 ProblemDetails JSON.
/// </summary>
public class GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            await HandleAsync(ctx, ex);
        }
    }

    private static Task HandleAsync(HttpContext ctx, Exception ex)
    {
        var (status, title, errors) = ex switch
        {
            ValidationException ve => (
                HttpStatusCode.BadRequest,
                "Validation failed",
                ve.Errors.GroupBy(e => e.PropertyName)
                         .ToDictionary(
                             g => g.Key,
                             g => g.Select(e => e.ErrorMessage).ToArray())),

            UnauthorizedAccessException => (
                HttpStatusCode.Unauthorized, "Unauthorized", null),

            KeyNotFoundException => (
                HttpStatusCode.NotFound, ex.Message, null),

            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.", null)
        };

        ctx.Response.ContentType = "application/problem+json";
        ctx.Response.StatusCode  = (int)status;

        var body = new
        {
            type     = $"https://httpstatuses.com/{(int)status}",
            title,
            status   = (int)status,
            traceId  = ctx.TraceIdentifier,
            errors
        };

        return ctx.Response.WriteAsync(JsonSerializer.Serialize(body,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}

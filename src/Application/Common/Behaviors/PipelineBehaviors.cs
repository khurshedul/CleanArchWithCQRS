using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace CleanArchWithCQRS.Application.Common.Behaviors;

// ─── 1. Validation Behavior ───────────────────────────────────────────────────

/// <summary>
/// Runs all FluentValidation validators for a request before the handler.
/// Throws ValidationException on failure — the API middleware converts it to 400.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (!validators.Any()) return await next();

        var context = new ValidationContext<TRequest>(request);
        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .ToList();

        if (failures.Count != 0)
            throw new ValidationException(failures);

        return await next();
    }
}

// ─── 2. Logging Behavior ──────────────────────────────────────────────────────

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        var requestName = typeof(TRequest).Name;
        logger.LogInformation("[START] {Request}", requestName);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var response = await next();
            sw.Stop();
            logger.LogInformation("[END] {Request} completed in {Elapsed}ms", requestName, sw.ElapsedMilliseconds);
            return response;
        }
        catch (Exception ex)
        {
            sw.Stop();
            logger.LogError(ex, "[ERROR] {Request} failed after {Elapsed}ms", requestName, sw.ElapsedMilliseconds);
            throw;
        }
    }
}

// ─── 3. Caching Behavior ─────────────────────────────────────────────────────

/// <summary>
/// Apply to queries by implementing ICacheable. Results are cached automatically.
/// </summary>
public interface ICacheable
{
    string CacheKey { get; }
    TimeSpan? CacheExpiry { get; }
    bool BypassCache { get; }
}

public sealed class CachingBehavior<TRequest, TResponse>(
    CleanArchWithCQRS.Application.Common.Interfaces.ICacheService cache,
    ILogger<CachingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : class
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (request is not ICacheable cacheable || cacheable.BypassCache)
            return await next();

        var cached = await cache.GetAsync<TResponse>(cacheable.CacheKey, ct);
        if (cached is not null)
        {
            logger.LogDebug("[CACHE HIT] {Key}", cacheable.CacheKey);
            return cached;
        }

        var response = await next();
        await cache.SetAsync(cacheable.CacheKey, response, cacheable.CacheExpiry, ct);
        logger.LogDebug("[CACHE MISS] {Key} — stored", cacheable.CacheKey);
        return response;
    }
}

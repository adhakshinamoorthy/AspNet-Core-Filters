using FiltersPOC.Api.Models;
using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;

namespace FiltersPOC.Api.Filters.ResourceFilters;

/// <summary>
/// FILTER TYPE 2 OF 6: Resource filter.
///
/// Resource filters run right after Authorization filters, and they wrap
/// almost the entire rest of the pipeline: model binding, Action filters,
/// the action method, Exception filters, and Result filters ALL happen
/// inside the <c>next()</c> call below.
///
/// This one caches successful GET responses for 20 seconds. On a cache
/// hit, it sets <c>context.Result</c> and returns WITHOUT calling
/// <c>next()</c> - exactly like the official docs'
/// "ShortCircuitingResourceFilter" example. That means on a cache hit,
/// model binding, Action filters, the action method, and Exception
/// filters are all skipped entirely.
///
/// Registered GLOBALLY in Program.cs, by type - so DI fills the
/// constructor automatically without needing [ServiceFilter]/[TypeFilter].
/// </summary>
public class SimpleCacheResourceFilter : IAsyncResourceFilter
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(20);

    private readonly IMemoryCache _cache;
    private readonly IFilterTrace _trace;

    public SimpleCacheResourceFilter(IMemoryCache cache, IFilterTrace trace)
    {
        _cache = cache;
        _trace = trace;
    }

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        _trace.Add("Resource", nameof(SimpleCacheResourceFilter), "OnResourceExecuting (before)");

        var isGet = HttpMethods.IsGet(context.HttpContext.Request.Method);
        var cacheKey = $"cache:{context.HttpContext.Request.Path}{context.HttpContext.Request.QueryString}";

        if (isGet && _cache.TryGetValue(cacheKey, out object? cachedValue))
        {
            _trace.Add("Resource", nameof(SimpleCacheResourceFilter), "OnResourceExecuting (before)",
                "CACHE HIT - short-circuiting, model binding/Action filters/action method will NOT run");

            // Short-circuit: set Result, do NOT call next().
            context.Result = new OkObjectResult(cachedValue);
            return;
        }

        if (isGet)
        {
            _trace.Add("Resource", nameof(SimpleCacheResourceFilter), "OnResourceExecuting (before)", "cache miss");
        }

        // Everything downstream (model binding, Action filters, the action
        // method, Exception filters, Result filters) runs inside next().
        var executedContext = await next();

        if (isGet
            && executedContext.Exception is null
            && executedContext.Result is ObjectResult { Value: not null } objectResult)
        {
            _cache.Set(cacheKey, objectResult.Value, CacheDuration);
        }

        _trace.Add("Resource", nameof(SimpleCacheResourceFilter), "OnResourceExecuted (after)");
    }
}

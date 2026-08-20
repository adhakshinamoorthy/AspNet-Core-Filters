using System.Diagnostics;
using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FiltersPOC.Api.Filters.ActionFilters;

/// <summary>
/// FILTER TYPE 3 OF 6 (part A): Action filter.
///
/// Action filters run immediately before and after the action METHOD
/// itself - after model binding has already happened, and before the
/// action's return value becomes a final result.
///
/// This one just times how long the action method takes and records it
/// in the trace. It's registered GLOBALLY in Program.cs, by type, so it
/// runs for every action on every controller.
/// </summary>
public class RequestTimingActionFilter : IAsyncActionFilter
{
    private readonly IFilterTrace _trace;

    public RequestTimingActionFilter(IFilterTrace trace)
    {
        _trace = trace;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        _trace.Add("Action", nameof(RequestTimingActionFilter), "OnActionExecuting (before)",
            $"about to call {context.ActionDescriptor.DisplayName}");

        var stopwatch = Stopwatch.StartNew();

        // Calls any remaining Action filters, then the action method itself.
        await next();

        stopwatch.Stop();

        _trace.Add("Action", nameof(RequestTimingActionFilter), "OnActionExecuted (after)",
            $"action method took {stopwatch.ElapsedMilliseconds}ms");
    }
}

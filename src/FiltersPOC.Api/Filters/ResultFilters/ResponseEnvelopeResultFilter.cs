using System.Diagnostics;
using FiltersPOC.Api.Models;
using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FiltersPOC.Api.Filters.ResultFilters;

/// <summary>
/// FILTER TYPE 5 OF 6: Result filter.
///
/// Result filters run immediately before and after the action RESULT is
/// executed - i.e. right around the point where the response body is
/// actually written to the client.
///
/// This one does two things:
///  1. Wraps every JSON response in a consistent ApiResponse envelope
///     (success flag + data + a "meta" block with timing and the filter
///     trace so far).
///  2. Writes the full trace-up-to-this-point into the "X-Filter-Trace"
///     response header. Headers MUST be set here, in OnResultExecuting,
///     BEFORE calling next() - by the time OnResultExecuted runs, the
///     docs note the response has probably already been sent, and
///     headers can no longer be changed.
///
/// WHY IAsyncAlwaysRunResultFilter INSTEAD OF IAsyncResultFilter?
/// A plain IResultFilter is SKIPPED when:
///   - an Authorization filter short-circuits (missing API key)
///   - a Resource filter short-circuits (a cache hit)
///   - an Exception filter turns an exception into a result
/// The "AlwaysRun" variant still runs in all three of those cases. Try
/// calling an endpoint with a wrong API key and look at the response -
/// you'll still get the envelope and the X-Filter-Trace header, because
/// this filter ran anyway.
///
/// Registered GLOBALLY in Program.cs, by type.
/// </summary>
public class ResponseEnvelopeResultFilter : IAsyncAlwaysRunResultFilter
{
    private readonly IFilterTrace _trace;

    public ResponseEnvelopeResultFilter(IFilterTrace trace)
    {
        _trace = trace;
    }

    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        _trace.Add("Result", nameof(ResponseEnvelopeResultFilter), "OnResultExecuting (before)");

        var stopwatch = Stopwatch.StartNew();

        if (context.Result is ObjectResult { Value: IApiResponseEnvelope })
        {
            // This is a cache-hit response being replayed by
            // SimpleCacheResourceFilter - it was already wrapped the
            // first time it ran. Wrapping it again would double-nest it.
        }
        else if (context.Result is ObjectResult objectResult && objectResult.Value is not null)
        {
            var isSuccessStatus = objectResult.StatusCode is null or >= 200 and < 300;

            var envelope = new ApiResponse
            {
                Success = isSuccessStatus,
                Data = objectResult.Value
            };

            context.Result = new ObjectResult(envelope) { StatusCode = objectResult.StatusCode };
        }

        // The trace embedded in the JSON body can only ever contain the
        // steps that happened BEFORE this line - anything that happens
        // after (like this filter's own "after" step, or the Resource
        // filter closing out) literally hasn't occurred yet. The header
        // set here has the same limitation for the same reason. Check the
        // server console for the complete, final list. See the README.
        if (context.Result is ObjectResult { Value: ApiResponse envelopeToStamp })
        {
            envelopeToStamp.Meta.FilterTrace = _trace.Steps.ToList();
        }

        context.HttpContext.Response.Headers["X-Filter-Trace"] = string.Join(" -> ", _trace.Steps);
        context.HttpContext.Response.Headers["X-Filter-Trace-Count"] = _trace.Steps.Count.ToString();

        await next();

        stopwatch.Stop();

        _trace.Add("Result", nameof(ResponseEnvelopeResultFilter), "OnResultExecuted (after)",
            $"took {stopwatch.ElapsedMilliseconds}ms - too late for the header/body, only visible in the console");
    }
}

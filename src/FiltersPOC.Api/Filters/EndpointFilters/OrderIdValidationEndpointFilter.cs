using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace FiltersPOC.Api.Filters.EndpointFilters;

/// <summary>
/// FILTER TYPE 6 OF 6: Endpoint filter.
///
/// Endpoint filters (IEndpointFilter) are the Minimal-API equivalent of
/// controller Action filters. They wrap a single route handler and can
/// inspect/change the arguments before it runs, and inspect/change the
/// result after. They're applied with .AddEndpointFilter&lt;T&gt;() in
/// Program.cs, not with an attribute, and they run in a completely
/// separate pipeline from controllers - MapGet("/api/quick-lookup/{id}")
/// never goes through OrdersController's Authorization/Resource/Action/
/// Exception/Result filters at all. That's a deliberate design choice in
/// this POC, so this endpoint cleanly demonstrates JUST the endpoint
/// filter, with nothing else in the way.
/// </summary>
public class OrderIdValidationEndpointFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var trace = context.HttpContext.RequestServices.GetRequiredService<IFilterTrace>();
        trace.Add("Endpoint", nameof(OrderIdValidationEndpointFilter), "InvokeAsync (before)");

        var id = context.GetArgument<int>(0);
        if (id <= 0)
        {
            trace.Add("Endpoint", nameof(OrderIdValidationEndpointFilter), "InvokeAsync (before)",
                "SHORT-CIRCUITED - id must be greater than 0");

            context.HttpContext.Response.Headers["X-Filter-Trace"] = string.Join(" -> ", trace.Steps);
            return Results.BadRequest(new { message = "Route value 'id' must be greater than 0." });
        }

        var result = await next(context);

        trace.Add("Endpoint", nameof(OrderIdValidationEndpointFilter), "InvokeAsync (after)");
        context.HttpContext.Response.Headers["X-Filter-Trace"] = string.Join(" -> ", trace.Steps);

        return result;
    }
}

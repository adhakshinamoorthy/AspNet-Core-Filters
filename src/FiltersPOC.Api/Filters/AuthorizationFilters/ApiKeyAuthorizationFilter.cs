using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FiltersPOC.Api.Filters.AuthorizationFilters;

/// <summary>
/// FILTER TYPE 1 OF 6: Authorization filter.
///
/// Authorization filters run FIRST in the pipeline, before model binding,
/// before Resource filters, before everything. They only have a "before"
/// step - there's no matching "after" step, because their only job is to
/// decide "can this request continue at all?"
///
/// This one checks for an "X-Api-Key" header. If it's missing or wrong,
/// it sets <c>context.Result</c>, which short-circuits the ENTIRE rest of
/// the pipeline - no Resource filter, Action filter, the action method,
/// Exception filter, or (normal) Result filter will run after that.
///
/// WHY [TypeFilter] INSTEAD OF A PLAIN ATTRIBUTE?
/// This class needs IConfiguration and IFilterTrace from DI, but a bare
/// attribute like [ApiKeyAuthorizationFilter] can't have constructor
/// dependencies - the runtime has to be able to build attributes with
/// `new`, using only the arguments written in the attribute itself.
/// [TypeFilter(typeof(ApiKeyAuthorizationFilter))], applied on
/// OrdersController, tells ASP.NET Core "build this type through DI
/// instead". See OrdersController.cs.
/// </summary>
public class ApiKeyAuthorizationFilter : IAsyncAuthorizationFilter
{
    private const string ApiKeyHeaderName = "X-Api-Key";

    private readonly IConfiguration _configuration;
    private readonly IFilterTrace _trace;

    public ApiKeyAuthorizationFilter(IConfiguration configuration, IFilterTrace trace)
    {
        _configuration = configuration;
        _trace = trace;
    }

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        _trace.Add("Authorization", nameof(ApiKeyAuthorizationFilter), "OnAuthorizationAsync");

        var expectedKey = _configuration["ApiSettings:ApiKey"];
        var providedKey = context.HttpContext.Request.Headers[ApiKeyHeaderName].ToString();

        if (string.IsNullOrEmpty(providedKey) || providedKey != expectedKey)
        {
            _trace.Add("Authorization", nameof(ApiKeyAuthorizationFilter), "OnAuthorizationAsync",
                "SHORT-CIRCUITED - missing or wrong X-Api-Key header");

            context.Result = new ObjectResult(new
            {
                error = "Unauthorized",
                message = $"Missing or invalid '{ApiKeyHeaderName}' header. Default demo key is in appsettings.json."
            })
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
        }

        return Task.CompletedTask;
    }
}

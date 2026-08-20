using FiltersPOC.Api.Exceptions;
using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FiltersPOC.Api.Filters.ExceptionFilters;

/// <summary>
/// FILTER TYPE 4 OF 6: Exception filter.
///
/// Exception filters only run if an UNHANDLED exception happens during
/// model binding, Action filters, or the action method itself. They do
/// NOT catch exceptions thrown inside Resource filters, Result filters,
/// or while the response body is being written - the docs are explicit
/// about this, and it's the reason middleware is usually a better place
/// for "catch everything" error handling; exception filters shine when
/// error handling needs to differ per-action (e.g. JSON for an API
/// action, an HTML error page for a view action).
///
/// Registered GLOBALLY in Program.cs, by type, so ILogger and
/// IHostEnvironment come from DI automatically.
/// </summary>
public class GlobalExceptionFilter : IExceptionFilter
{
    private readonly IFilterTrace _trace;
    private readonly ILogger<GlobalExceptionFilter> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionFilter(IFilterTrace trace, ILogger<GlobalExceptionFilter> logger, IHostEnvironment environment)
    {
        _trace = trace;
        _logger = logger;
        _environment = environment;
    }

    public void OnException(ExceptionContext context)
    {
        _trace.Add("Exception", nameof(GlobalExceptionFilter), "OnException",
            context.Exception.GetType().Name);

        _logger.LogError(context.Exception, "Unhandled exception on {Path}", context.HttpContext.Request.Path);

        var (statusCode, message) = context.Exception switch
        {
            OrderNotFoundException notFound => (StatusCodes.Status404NotFound, notFound.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        context.Result = new ObjectResult(new
        {
            error = context.Exception.GetType().Name,
            message,
            detail = _environment.IsDevelopment() ? context.Exception.ToString() : null
        })
        {
            StatusCode = statusCode
        };

        // Marking the exception as handled stops it from being re-thrown
        // further up the pipeline.
        context.ExceptionHandled = true;
    }
}

using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace FiltersPOC.Api.Filters.ActionFilters;

/// <summary>
/// FILTER TYPE 3 OF 6 (part B): Action filter.
///
/// This is the same pattern the official ASP.NET Core docs use for
/// "ValidateModelAttribute" - a plain attribute-based Action filter.
/// Unlike RequestTimingActionFilter, it's applied ACTION-SCOPED (only on
/// OrdersController.Create - see [ValidateModel] there), not globally.
///
/// A DIFFERENT WAY TO GET A DEPENDENCY:
/// Plain attributes can't take constructor dependencies from DI (the
/// framework builds them with a parameterless `new`). Rather than wrap
/// this in [TypeFilter] like ApiKeyAuthorizationFilter, this filter just
/// resolves IFilterTrace directly from HttpContext.RequestServices inside
/// the method. That's a lightweight option for a single, simple
/// dependency - for anything more involved, prefer [TypeFilter]/
/// [ServiceFilter] (constructor injection) instead, since it's easier to
/// unit test.
/// </summary>
public class ValidateModelAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var trace = context.HttpContext.RequestServices.GetRequiredService<IFilterTrace>();
        trace.Add("Action", nameof(ValidateModelAttribute), "OnActionExecuting (before)");

        if (!context.ModelState.IsValid)
        {
            trace.Add("Action", nameof(ValidateModelAttribute), "OnActionExecuting (before)",
                "SHORT-CIRCUITED - model validation failed");

            context.Result = new BadRequestObjectResult(context.ModelState);
        }

        base.OnActionExecuting(context);
    }

    public override void OnActionExecuted(ActionExecutedContext context)
    {
        var trace = context.HttpContext.RequestServices.GetRequiredService<IFilterTrace>();
        trace.Add("Action", nameof(ValidateModelAttribute), "OnActionExecuted (after)");

        base.OnActionExecuted(context);
    }
}

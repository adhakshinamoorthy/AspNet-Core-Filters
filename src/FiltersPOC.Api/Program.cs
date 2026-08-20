using FiltersPOC.Api.Filters.ActionFilters;
using FiltersPOC.Api.Filters.EndpointFilters;
using FiltersPOC.Api.Filters.ExceptionFilters;
using FiltersPOC.Api.Filters.ResourceFilters;
using FiltersPOC.Api.Filters.ResultFilters;
using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------
// SERVICES
// ---------------------------------------------------------------------

// A brand-new FilterTrace is created for every single HTTP request
// (Scoped lifetime). Every filter that runs during that request writes
// a line into it, so the pipeline is visible live - in the response
// header, in the response body, and in this console.
builder.Services.AddScoped<IFilterTrace, FilterTrace>();

// A simple in-memory "database" of orders. One instance for the app's
// whole lifetime (Singleton).
builder.Services.AddSingleton<IOrderService, OrderService>();

// Backing store for SimpleCacheResourceFilter's response cache.
builder.Services.AddMemoryCache();

// IMPORTANT GOTCHA: [ApiController] normally short-circuits invalid
// model state automatically, using its OWN built-in filter that runs
// before any custom action filter gets a turn. Left in its default
// state, that built-in behavior would silently swallow the request
// before ValidateModelAttribute (see Filters/ActionFilters) ever ran -
// it would become dead code. Turning it off here is what makes our
// own filter the one that actually runs, so its short-circuit shows up
// correctly in the X-Filter-Trace header.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

builder.Services.AddControllers(options =>
{
    // These 4 filters are added GLOBALLY, by TYPE (not by instance).
    // ASP.NET Core creates a new instance of each one for every request
    // and fills their constructor parameters from DI automatically -
    // this is called "type activation". See the README for how this
    // differs from [ServiceFilter] and [TypeFilter] on attributes.
    options.Filters.Add<RequestTimingActionFilter>();     // Action filter    (global scope)
    options.Filters.Add<SimpleCacheResourceFilter>();     // Resource filter  (global scope)
    options.Filters.Add<GlobalExceptionFilter>();         // Exception filter (global scope)
    options.Filters.Add<ResponseEnvelopeResultFilter>();  // Result filter    (global scope, always-run)
});

var app = builder.Build();

// ---------------------------------------------------------------------
// MIDDLEWARE PIPELINE
// ---------------------------------------------------------------------

// Serves wwwroot/index.html - the live, in-browser filter dashboard.
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

// A Minimal API endpoint, kept deliberately separate from the
// controller above. Endpoint filters (IEndpointFilter) are the
// Minimal-API equivalent of Action filters - this is the 6th and last
// filter type. Applied with .AddEndpointFilter<T>(), not an attribute.
app.MapGet("/api/quick-lookup/{id:int}", (int id, IOrderService orderService) =>
    {
        var order = orderService.GetById(id);
        return order is not null
            ? Results.Ok(order)
            : Results.NotFound(new { message = $"Order {id} was not found." });
    })
    .AddEndpointFilter<OrderIdValidationEndpointFilter>()
    .WithName("QuickLookupOrder");

app.Run();

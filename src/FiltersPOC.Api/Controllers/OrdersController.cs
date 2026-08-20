using FiltersPOC.Api.Exceptions;
using FiltersPOC.Api.Filters.ActionFilters;
using FiltersPOC.Api.Filters.AuthorizationFilters;
using FiltersPOC.Api.Models;
using FiltersPOC.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FiltersPOC.Api.Controllers;

/// <summary>
/// Every request to this controller passes through, in order:
///   1. ApiKeyAuthorizationFilter    (Authorization - controller scope, via [TypeFilter])
///   2. SimpleCacheResourceFilter    (Resource      - global scope)
///   3. RequestTimingActionFilter    (Action        - global scope)
///   4. ValidateModelAttribute       (Action        - action scope, POST only)
///   5. the action method itself
///   6. GlobalExceptionFilter        (Exception     - global scope, only if something throws)
///   7. ResponseEnvelopeResultFilter (Result        - global scope, always runs)
///
/// Global filters run OUTSIDE controller/action filters, so the true
/// order (see README for the full table) interleaves these - the
/// X-Filter-Trace response header shows the real, live order for any
/// given request.
/// </summary>
[ApiController]
[Route("api/orders")]
[TypeFilter(typeof(ApiKeyAuthorizationFilter))]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    /// <summary>
    /// GET /api/orders
    /// Call it twice within 20 seconds and compare the trace - the
    /// second call is served entirely from SimpleCacheResourceFilter's
    /// cache, so the Action filter and this method both get skipped.
    /// </summary>
    [HttpGet]
    public IActionResult GetAll()
    {
        var orders = _orderService.GetAll();
        return Ok(orders);
    }

    /// <summary>
    /// GET /api/orders/5
    /// Try an id that doesn't exist (e.g. 999) to see GlobalExceptionFilter
    /// turn a thrown exception into a clean 404.
    /// </summary>
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var order = _orderService.GetById(id);
        if (order is null)
        {
            // Deliberately throwing (instead of returning NotFound())
            // is what lets GlobalExceptionFilter demonstrate exception
            // handling instead of a normal short-circuit.
            throw new OrderNotFoundException(id);
        }

        return Ok(order);
    }

    /// <summary>
    /// POST /api/orders
    /// [ValidateModel] is action-scoped - it only runs here, not on the
    /// other actions in this controller. Send an invalid body (e.g.
    /// Quantity = 0) to see it short-circuit with a 400 before Create()
    /// ever runs.
    /// </summary>
    [HttpPost]
    [ValidateModel]
    public IActionResult Create([FromBody] CreateOrderRequest request)
    {
        var order = _orderService.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>
    /// GET /api/orders/crash
    /// Always throws, on purpose, so GlobalExceptionFilter and the
    /// "always run" Result filter can be seen working together even
    /// when something goes badly wrong.
    /// </summary>
    [HttpGet("crash")]
    public IActionResult Crash()
    {
        throw new InvalidOperationException(
            "This endpoint always throws - it exists purely to demo the Exception filter.");
    }
}

namespace FiltersPOC.Api.Exceptions;

/// <summary>
/// Thrown deliberately by <c>OrdersController.GetById</c> when an order
/// doesn't exist, instead of just returning <c>NotFound()</c>. This lets
/// the POC show <c>GlobalExceptionFilter</c> turning a real exception
/// into a clean, consistent JSON error.
/// </summary>
public class OrderNotFoundException : Exception
{
    public int OrderId { get; }

    public OrderNotFoundException(int orderId)
        : base($"Order with id {orderId} was not found.")
    {
        OrderId = orderId;
    }
}

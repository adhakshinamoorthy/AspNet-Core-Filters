using System.Collections.Concurrent;
using System.Threading;
using FiltersPOC.Api.Models;

namespace FiltersPOC.Api.Services;

/// <summary>
/// A simple thread-safe, in-memory "database" of orders, registered as a
/// Singleton (one instance for the whole app's lifetime). No real
/// database is needed for this POC - the whole point is filters, not data
/// access.
/// </summary>
public class OrderService : IOrderService
{
    private readonly ConcurrentDictionary<int, Order> _orders = new();
    private int _nextId;

    public OrderService()
    {
        Create(new CreateOrderRequest { CustomerName = "Dhakshina", ProductName = "Mechanical Keyboard", Quantity = 1, TotalAmount = 89.99m });
        Create(new CreateOrderRequest { CustomerName = "Arun", ProductName = "27-inch Monitor", Quantity = 2, TotalAmount = 549.00m });
        Create(new CreateOrderRequest { CustomerName = "Priya", ProductName = "USB-C Dock", Quantity = 3, TotalAmount = 210.50m });
    }

    public IEnumerable<Order> GetAll() => _orders.Values.OrderBy(o => o.Id);

    public Order? GetById(int id) => _orders.GetValueOrDefault(id);

    public Order Create(CreateOrderRequest request)
    {
        var id = Interlocked.Increment(ref _nextId);

        var order = new Order
        {
            Id = id,
            CustomerName = request.CustomerName,
            ProductName = request.ProductName,
            Quantity = request.Quantity,
            TotalAmount = request.TotalAmount,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _orders[id] = order;
        return order;
    }
}

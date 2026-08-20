using FiltersPOC.Api.Models;

namespace FiltersPOC.Api.Services;

public interface IOrderService
{
    IEnumerable<Order> GetAll();
    Order? GetById(int id);
    Order Create(CreateOrderRequest request);
}

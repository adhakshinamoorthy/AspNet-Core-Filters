namespace FiltersPOC.Api.Models;

/// <summary>
/// A simple order. Kept in memory by <see cref="Services.OrderService"/> -
/// there is no database in this POC, so the focus stays on filters.
/// </summary>
public class Order
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

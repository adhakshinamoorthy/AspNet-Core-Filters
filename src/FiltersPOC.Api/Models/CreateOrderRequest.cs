using System.ComponentModel.DataAnnotations;

namespace FiltersPOC.Api.Models;

/// <summary>
/// The shape a client sends to create an order. The [Required]/[Range]
/// rules below are checked by the <c>ValidateModelAttribute</c> action
/// filter BEFORE <c>OrdersController.Create</c> ever runs - the controller
/// method never even sees an invalid request.
/// </summary>
public class CreateOrderRequest
{
    [Required(ErrorMessage = "CustomerName is required.")]
    [MinLength(2, ErrorMessage = "CustomerName must be at least 2 characters.")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "ProductName is required.")]
    public string ProductName { get; set; } = string.Empty;

    [Range(1, 1000, ErrorMessage = "Quantity must be between 1 and 1000.")]
    public int Quantity { get; set; }

    [Range(0.01, 1_000_000, ErrorMessage = "TotalAmount must be greater than 0.")]
    public decimal TotalAmount { get; set; }
}

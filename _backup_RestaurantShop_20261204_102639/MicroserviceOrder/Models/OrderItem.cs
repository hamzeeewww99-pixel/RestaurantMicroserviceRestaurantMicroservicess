using System.ComponentModel.DataAnnotations;

namespace MicroserviceOrder.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int FoodOrderId { get; set; }
    public int MenuItemId { get; set; }

    [Required, MaxLength(100)]
    public string MenuItemName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; } = 1;
}

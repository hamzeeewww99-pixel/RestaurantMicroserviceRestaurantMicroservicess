using System.ComponentModel.DataAnnotations;

namespace MicroserviceOrder.Models;

public class FoodOrder
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, MaxLength(250)]
    public string DeliveryAddress { get; set; } = string.Empty;

    public int RestaurantId { get; set; }
    public int? CourierId { get; set; }
    public string Status { get; set; } = "New";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<OrderItem> Items { get; set; } = new();
}

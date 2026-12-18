using System.ComponentModel.DataAnnotations;

namespace MicroserviceCourier.Models;

public class Delivery
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int CourierId { get; set; }

    [Required, MaxLength(250)]
    public string DeliveryAddress { get; set; } = string.Empty;

    public string Status { get; set; } = "Assigned";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeliveredAt { get; set; }
}

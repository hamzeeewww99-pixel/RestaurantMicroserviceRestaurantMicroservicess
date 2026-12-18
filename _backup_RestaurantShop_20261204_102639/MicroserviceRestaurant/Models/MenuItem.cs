
using System.ComponentModel.DataAnnotations;

namespace MicroserviceRestaurant.Models;

public class MenuItem
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Price { get; set; }

    public bool IsAvailable { get; set; } = true;

    public int RestaurantId { get; set; }

    [MaxLength(300)]
    public string? ImageUrl { get; set; }
}

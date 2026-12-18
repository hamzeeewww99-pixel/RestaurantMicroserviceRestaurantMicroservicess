using System.ComponentModel.DataAnnotations;

namespace MicroserviceRestaurant.Models;

public class Restaurant
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    public List<MenuItem> MenuItems { get; set; } = new();
}

using System.ComponentModel.DataAnnotations;

namespace RestaurantWeb.Models;

public class AppUser
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Role { get; set; } = "Customer";

    public int? LinkedEntityId { get; set; }
}

using System.ComponentModel.DataAnnotations;

namespace MicroserviceCourier.Models;

public class Courier
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    public bool IsAvailable { get; set; } = true;
}

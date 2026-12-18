namespace MicroserviceComposite.Contracts;

public class DeliveryInfo
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int CourierId { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}

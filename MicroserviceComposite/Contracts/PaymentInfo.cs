namespace MicroserviceComposite.Contracts;

public class PaymentInfo
{
    public long Id { get; set; }

    public long OrderId { get; set; }

    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }

    public string Status { get; set; } = string.Empty;
}
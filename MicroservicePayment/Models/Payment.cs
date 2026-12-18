using Microsoft.EntityFrameworkCore;

namespace MicroservicePayment.Models;

public class Payment
{
    public long Id { get; set; }

    public long OrderId { get; set; }

    [Precision(18, 2)]
    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

    public string Status { get; set; } = "Pending";
}
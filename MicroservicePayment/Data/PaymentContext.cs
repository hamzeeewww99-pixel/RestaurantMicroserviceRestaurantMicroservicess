using Microsoft.EntityFrameworkCore;
using MicroservicePayment.Models;

namespace MicroservicePayment.Data;

public class PaymentContext : DbContext
{
    public PaymentContext(DbContextOptions<PaymentContext> options)
        : base(options)
    {
    }

    public DbSet<Payment> Payments { get; set; } = null!;
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MicroservicePayment.Data;
using MicroservicePayment.Models;
using System.Net;

namespace MicroservicePayment.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly PaymentContext _context;
    private readonly IHttpClientFactory _httpClientFactory;

    public PaymentsController(
        PaymentContext context,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
    }

    // GET: api/Payments
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Payment>>> GetPayments()
    {
        return await _context.Payments
            .AsNoTracking()
            .ToListAsync();
    }

    // GET: api/Payments/by-order/1
    [HttpGet("by-order/{orderId:long}")]
    public async Task<ActionResult<IEnumerable<Payment>>> GetPaymentsByOrder(
        long orderId)
    {
        var payments = await _context.Payments
            .AsNoTracking()
            .Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.PaymentDate)
            .ToListAsync();

        return Ok(payments);
    }

    // GET: api/Payments/1
    [HttpGet("{id:long}")]
    public async Task<ActionResult<Payment>> GetPayment(long id)
    {
        var payment = await _context.Payments.FindAsync(id);

        if (payment == null)
            return NotFound("Payment does not exist.");

        return Ok(payment);
    }

    // POST: api/Payments
    [HttpPost]
    public async Task<ActionResult<Payment>> PostPayment(Payment payment)
    {
        if (payment.OrderId <= 0)
            return BadRequest("OrderId is required.");

        if (payment.Amount <= 0)
            return BadRequest("Payment amount must be greater than zero.");

        // Verify that the order exists in MicroserviceOrder
        var check = await VerifyOrderAsync(payment.OrderId);

        if (check.StatusCode.HasValue)
            return StatusCode(check.StatusCode.Value, check.Error);

        payment.Id = 0;
        payment.PaymentDate = DateTime.UtcNow;

        if (string.IsNullOrWhiteSpace(payment.Status))
            payment.Status = "Pending";
        else
            payment.Status = payment.Status.Trim();

        _context.Payments.Add(payment);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetPayment),
            new { id = payment.Id },
            payment);
    }

    // PUT: api/Payments/1
    [HttpPut("{id:long}")]
    public async Task<IActionResult> PutPayment(
        long id,
        Payment updatedPayment)
    {
        if (id != updatedPayment.Id)
            return BadRequest("Payment ID mismatch.");

        if (updatedPayment.OrderId <= 0)
            return BadRequest("OrderId is required.");

        if (updatedPayment.Amount <= 0)
            return BadRequest("Payment amount must be greater than zero.");

        var payment = await _context.Payments.FindAsync(id);

        if (payment == null)
            return NotFound("Payment does not exist.");

        // Verify the updated order
        var check = await VerifyOrderAsync(updatedPayment.OrderId);

        if (check.StatusCode.HasValue)
            return StatusCode(check.StatusCode.Value, check.Error);

        payment.OrderId = updatedPayment.OrderId;
        payment.Amount = updatedPayment.Amount;
        payment.Status = updatedPayment.Status?.Trim() ?? "Pending";

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/Payments/1
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeletePayment(long id)
    {
        var payment = await _context.Payments.FindAsync(id);

        if (payment == null)
            return NotFound("Payment does not exist.");

        _context.Payments.Remove(payment);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Verify order through HTTP REST API
    private async Task<(int? StatusCode, string? Error)>
        VerifyOrderAsync(long orderId)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("OrderService");

            using var response = await client.GetAsync(
                $"api/orders/{orderId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return (400, "Order does not exist.");

            if (!response.IsSuccessStatusCode)
                return (502, "Unable to verify the order.");

            return (null, null);
        }
        catch (HttpRequestException)
        {
            return (503, "Order service is unavailable.");
        }
        catch (TaskCanceledException)
        {
            return (503, "Order service request timed out.");
        }
    }
}

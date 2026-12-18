using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MicroserviceCourier.Data;
using MicroserviceCourier.Models;

namespace MicroserviceCourier.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DeliveriesController : ControllerBase
{
    private readonly CourierContext _db;
    public DeliveriesController(CourierContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Delivery>>> GetAll() =>
        await _db.Deliveries.AsNoTracking().ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Delivery>> GetById(int id)
    {
        var delivery = await _db.Deliveries.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        return delivery is null ? NotFound() : Ok(delivery);
    }

    [HttpGet("by-order/{orderId:int}")]
    public async Task<ActionResult<Delivery>> GetByOrder(int orderId)
    {
        var delivery = await _db.Deliveries.AsNoTracking().FirstOrDefaultAsync(d => d.OrderId == orderId);
        return delivery is null ? NotFound() : Ok(delivery);
    }

    [HttpPost]
    public async Task<ActionResult<Delivery>> Create(Delivery delivery)
    {
        var courier = await _db.Couriers.FindAsync(delivery.CourierId);
        if (courier is null) return BadRequest("CourierId does not refer to an existing courier.");
        if (!courier.IsAvailable) return Conflict("Courier is not available.");
        if (await _db.Deliveries.AnyAsync(d => d.OrderId == delivery.OrderId))
            return Conflict("A delivery already exists for this order.");

        delivery.Id = 0;
        delivery.CreatedAt = DateTime.UtcNow;
        delivery.Status = "Assigned";
        courier.IsAvailable = false;
        _db.Deliveries.Add(delivery);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = delivery.Id }, delivery);
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status)
    {
        var delivery = await _db.Deliveries.FindAsync(id);
        if (delivery is null) return NotFound();
        if (string.IsNullOrWhiteSpace(status)) return BadRequest("Status is required.");
        delivery.Status = status.Trim();
        if (string.Equals(delivery.Status, "Delivered", StringComparison.OrdinalIgnoreCase))
        {
            delivery.DeliveredAt = DateTime.UtcNow;
            var courier = await _db.Couriers.FindAsync(delivery.CourierId);
            if (courier is not null) courier.IsAvailable = true;
        }
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

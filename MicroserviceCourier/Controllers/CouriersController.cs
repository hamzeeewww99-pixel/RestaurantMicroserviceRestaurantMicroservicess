using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MicroserviceCourier.Data;
using MicroserviceCourier.Models;

namespace MicroserviceCourier.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CouriersController : ControllerBase
{
    private readonly CourierContext _db;
    public CouriersController(CourierContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Courier>>> GetAll() =>
        await _db.Couriers.AsNoTracking().ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Courier>> GetById(int id)
    {
        var courier = await _db.Couriers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return courier is null ? NotFound() : Ok(courier);
    }

    [HttpPost]
    public async Task<ActionResult<Courier>> Create(Courier courier)
    {
        courier.Id = 0;
        _db.Couriers.Add(courier);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = courier.Id }, courier);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Courier input)
    {
        var courier = await _db.Couriers.FindAsync(id);
        if (courier is null) return NotFound();
        courier.Name = input.Name;
        courier.Phone = input.Phone;
        courier.IsAvailable = input.IsAvailable;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var courier = await _db.Couriers.FindAsync(id);
        if (courier is null) return NotFound();
        var hasDeliveries = await _db.Deliveries.AnyAsync(d => d.CourierId == id);
        if (hasDeliveries) return Conflict("Courier has delivery records and cannot be deleted.");
        _db.Couriers.Remove(courier);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

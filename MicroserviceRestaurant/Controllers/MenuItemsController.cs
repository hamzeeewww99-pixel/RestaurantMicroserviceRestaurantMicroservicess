using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MicroserviceRestaurant.Data;
using MicroserviceRestaurant.Models;

namespace MicroserviceRestaurant.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MenuItemsController : ControllerBase
{
    private readonly RestaurantContext _db;
    public MenuItemsController(RestaurantContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MenuItem>>> GetAll([FromQuery] int? restaurantId)
    {
        var query = _db.MenuItems.AsNoTracking().AsQueryable();
        if (restaurantId.HasValue) query = query.Where(m => m.RestaurantId == restaurantId.Value);
        return await query.ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MenuItem>> GetById(int id)
    {
        var item = await _db.MenuItems.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<MenuItem>> Create(MenuItem item)
    {
        var restaurantExists = await _db.Restaurants.AnyAsync(r => r.Id == item.RestaurantId);
        if (!restaurantExists) return BadRequest("RestaurantId does not refer to an existing restaurant.");
        item.Id = 0;
        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync();

        if (string.IsNullOrWhiteSpace(item.ImageUrl))
        {
            item.ImageUrl = $"/images/menu/{item.RestaurantId}/{item.Id}.jpg";
            await _db.SaveChangesAsync();
        }

        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, MenuItem input)
    {
        var item = await _db.MenuItems.FindAsync(id);
        if (item is null) return NotFound();
        var restaurantExists = await _db.Restaurants.AnyAsync(r => r.Id == input.RestaurantId);
        if (!restaurantExists) return BadRequest("RestaurantId does not refer to an existing restaurant.");
        item.Name = input.Name;
        item.Price = input.Price;
        item.IsAvailable = input.IsAvailable;
        item.RestaurantId = input.RestaurantId;
        if (!string.IsNullOrWhiteSpace(input.ImageUrl)) item.ImageUrl = input.ImageUrl;
        if (string.IsNullOrWhiteSpace(item.ImageUrl)) item.ImageUrl = $"/images/menu/{item.RestaurantId}/{item.Id}.jpg";
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.MenuItems.FindAsync(id);
        if (item is null) return NotFound();
        _db.MenuItems.Remove(item);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

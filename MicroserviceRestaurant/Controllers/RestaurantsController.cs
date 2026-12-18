using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MicroserviceRestaurant.Data;
using MicroserviceRestaurant.Models;

namespace MicroserviceRestaurant.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RestaurantsController : ControllerBase
{
    private readonly RestaurantContext _db;
    public RestaurantsController(RestaurantContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Restaurant>>> GetAll() =>
        await _db.Restaurants.Include(r => r.MenuItems).AsNoTracking().ToListAsync();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Restaurant>> GetById(int id)
    {
        var restaurant = await _db.Restaurants.Include(r => r.MenuItems)
            .AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        return restaurant is null ? NotFound() : Ok(restaurant);
    }

    [HttpPost]
    public async Task<ActionResult<Restaurant>> Create(Restaurant restaurant)
    {
        restaurant.Id = 0;
        _db.Restaurants.Add(restaurant);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = restaurant.Id }, restaurant);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Restaurant input)
    {
        var restaurant = await _db.Restaurants.FindAsync(id);
        if (restaurant is null) return NotFound();
        restaurant.Name = input.Name;
        restaurant.Address = input.Address;
        restaurant.Phone = input.Phone;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var restaurant = await _db.Restaurants.FindAsync(id);
        if (restaurant is null) return NotFound();
        _db.Restaurants.Remove(restaurant);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

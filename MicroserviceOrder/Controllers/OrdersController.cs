
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MicroserviceOrder.Data;
using MicroserviceOrder.Models;

namespace MicroserviceOrder.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly OrderContext _db;
    private readonly IHttpClientFactory _httpClientFactory;

    public OrdersController(
        OrderContext db,
        IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
    }

    // GET: api/Orders
    [HttpGet]
    public async Task<ActionResult<IEnumerable<FoodOrder>>> GetAll()
    {
        return await _db.Orders
            .Include(o => o.Items)
            .AsNoTracking()
            .ToListAsync();
    }

    // GET: api/Orders/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<FoodOrder>> GetById(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        return order is null ? NotFound() : Ok(order);
    }

    // POST: api/Orders
    [HttpPost]
    public async Task<ActionResult<FoodOrder>> Create(FoodOrder order)
    {
        if (order.RestaurantId <= 0)
            return BadRequest("RestaurantId is required.");

        if (order.Items is null || order.Items.Count == 0)
            return BadRequest("Add at least one order item.");

        // Check the restaurant and menu items through REST API
        try
        {
            var client = _httpClientFactory.CreateClient("RestaurantService");

            // Verify that the restaurant exists
            using var restaurantResponse = await client.GetAsync(
                $"api/restaurants/{order.RestaurantId}");

            if (restaurantResponse.StatusCode == HttpStatusCode.NotFound)
                return BadRequest("Restaurant does not exist.");

            if (!restaurantResponse.IsSuccessStatusCode)
                return StatusCode(502, "Restaurant service returned an error.");

            var restaurant = await restaurantResponse
                .Content.ReadFromJsonAsync<RestaurantApiInfo>();

            if (restaurant is null)
                return StatusCode(502, "Invalid restaurant response.");

            // Verify every menu item
            foreach (var item in order.Items)
            {
                if (item.MenuItemId <= 0)
                    return BadRequest("MenuItemId is required.");

                if (item.Quantity <= 0)
                    return BadRequest("Item quantity must be greater than zero.");

                using var menuResponse = await client.GetAsync(
                    $"api/menuitems/{item.MenuItemId}");

                if (menuResponse.StatusCode == HttpStatusCode.NotFound)
                    return BadRequest(
                        $"Menu item {item.MenuItemId} does not exist.");

                if (!menuResponse.IsSuccessStatusCode)
                    return StatusCode(502, "Menu service returned an error.");

                var menuItem = await menuResponse
                    .Content.ReadFromJsonAsync<MenuItemApiInfo>();

                if (menuItem is null)
                    return StatusCode(502, "Invalid menu item response.");

                if (menuItem.RestaurantId != order.RestaurantId)
                    return BadRequest(
                        $"Menu item {item.MenuItemId} does not belong to this restaurant.");

                if (!menuItem.IsAvailable)
                    return BadRequest(
                        $"Menu item {menuItem.Name} is not available.");

                // Use the real menu data, not client-provided values
                item.MenuItemName = menuItem.Name;
                item.UnitPrice = menuItem.Price;
                item.Id = 0;
            }
        }
        catch (HttpRequestException)
        {
            return StatusCode(
                503,
                "Restaurant service is unavailable.");
        }
        catch (TaskCanceledException)
        {
            return StatusCode(
                504,
                "Restaurant service request timed out.");
        }
        catch (JsonException)
        {
            return StatusCode(
                502,
                "Restaurant service returned invalid data.");
        }

        // Save the validated order
        order.Id = 0;
        order.CreatedAt = DateTime.UtcNow;
        order.Status = "New";
        order.CourierId = null;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetById),
            new { id = order.Id },
            order);
    }

    // PUT: api/Orders/1/status
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] string status)
    {
        var order = await _db.Orders.FindAsync(id);

        if (order is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(status))
            return BadRequest("Status is required.");

        order.Status = status.Trim();

        await _db.SaveChangesAsync();

        return NoContent();
    }

    // PUT: api/Orders/1/assign-courier/1
    [HttpPut("{id:int}/assign-courier/{courierId:int}")]
    public async Task<IActionResult> AssignCourier(
        int id,
        int courierId)
    {
        var order = await _db.Orders.FindAsync(id);

        if (order is null)
            return NotFound();

        order.CourierId = courierId;
        order.Status = "AssignedToCourier";

        await _db.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/Orders/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
            return NotFound();

        _db.Orders.Remove(order);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    // Data received from Restaurant microservice
    private class RestaurantApiInfo
    {
        public int Id { get; set; }
    }

    private class MenuItemApiInfo
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsAvailable { get; set; }
        public int RestaurantId { get; set; }
    }
}

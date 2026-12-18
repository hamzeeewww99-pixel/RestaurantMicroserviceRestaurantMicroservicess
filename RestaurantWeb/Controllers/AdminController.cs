
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantWeb.Models;

namespace RestaurantWeb.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IHttpClientFactory _factory;
    public AdminController(IHttpClientFactory factory) => _factory = factory;

    private int RestaurantId => int.TryParse(User.FindFirst("LinkedEntityId")?.Value, out var id) ? id : 1;

    public async Task<IActionResult> Index()
    {
        var restaurantClient = _factory.CreateClient("Restaurant");
        var orderClient = _factory.CreateClient("Order");
        var courierClient = _factory.CreateClient("Courier");
        var vm = new AdminDashboardViewModel();
        try
        {
            vm.Restaurant = await restaurantClient.GetFromJsonAsync<RestaurantDto>($"api/restaurants/{RestaurantId}");
            vm.MenuItems = await restaurantClient.GetFromJsonAsync<List<MenuItemDto>>($"api/menuitems?restaurantId={RestaurantId}") ?? new();
            vm.Orders = (await orderClient.GetFromJsonAsync<List<FoodOrderDto>>("api/orders") ?? new())
                .Where(o => o.RestaurantId == RestaurantId).OrderByDescending(o => o.CreatedAt).ToList();
            vm.Couriers = await courierClient.GetFromJsonAsync<List<CourierDto>>("api/couriers") ?? new();
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "ирор.";
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMenuItem(string name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name) || price <= 0)
        {
            TempData["Message"] = "Введите название блюда и цену больше нуля";
            return RedirectToAction(nameof(Index));
        }
        var client = _factory.CreateClient("Restaurant");
        using var response = await client.PostAsJsonAsync("api/menuitems", new
        {
            Name = name.Trim(),
            Price = price,
            IsAvailable = true,
            RestaurantId
        });
        TempData["Message"] = response.IsSuccessStatusCode ? "удалось добавить блюдо." : "Не удалось добавить блюдо: " + await response.Content.ReadAsStringAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMenuItem(int id)
    {
        var client = _factory.CreateClient("Restaurant");
        using var response = await client.DeleteAsync($"api/menuitems/{id}");
        TempData["Message"] = response.IsSuccessStatusCode ? " удалось удалить блюдо." : "Не удалось удалить блюдо.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int id, string status)
    {
        var client = _factory.CreateClient("Order");
        using var response = await client.PutAsJsonAsync($"api/orders/{id}/status", status);
        TempData["Message"] = response.IsSuccessStatusCode ? "Статус заказа обновлён.." : "Не Статус заказа обновлён..";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignCourier(int orderId, int courierId)
    {
        var orderClient = _factory.CreateClient("Order");
        var courierClient = _factory.CreateClient("Courier");
        try
        {
            var order = await orderClient.GetFromJsonAsync<FoodOrderDto>($"api/orders/{orderId}");
            if (order is null || order.RestaurantId != RestaurantId)
            {
                TempData["Message"] = "Заказ не найден или не относится к вашему ресторану.";
                return RedirectToAction(nameof(Index));
            }
            using var deliveryResponse = await courierClient.PostAsJsonAsync("api/deliveries", new
            {
                OrderId = orderId,
                CourierId = courierId,
                DeliveryAddress = order.DeliveryAddress
            });
            if (!deliveryResponse.IsSuccessStatusCode)
            {
                TempData["Message"] = "Не удалось создать доставку: " + await deliveryResponse.Content.ReadAsStringAsync();
                return RedirectToAction(nameof(Index));
            }
            using var assignResponse = await orderClient.PutAsync($"api/orders/{orderId}/assign-courier/{courierId}", null);
            TempData["Message"] = assignResponse.IsSuccessStatusCode ? "Заказ назначен курьеру." : "Доставка создана, но не удалось обновить заказ; проверьте его статус.";
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "Не удалось связаться со службой заказов или курьеров.";
        }
        return RedirectToAction(nameof(Index));
    }
}

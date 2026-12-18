
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantWeb.Models;

namespace RestaurantWeb.Controllers;

[Authorize(Roles = "Customer")]
public class CustomerController : Controller
{
    private readonly IHttpClientFactory _factory;
    public CustomerController(IHttpClientFactory factory) => _factory = factory;

    public async Task<IActionResult> Index()
    {
        var restaurantClient = _factory.CreateClient("Restaurant");
        var orderClient = _factory.CreateClient("Order");
        var vm = new CustomerDashboardViewModel();

        try
        {
            vm.Restaurants = await restaurantClient.GetFromJsonAsync<List<RestaurantDto>>("api/restaurants") ?? new();
            var allOrders = await orderClient.GetFromJsonAsync<List<FoodOrderDto>>("api/orders") ?? new();
            vm.Orders = allOrders
                .Where(o => string.Equals(o.CustomerName, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "Не удалось подключиться к службам. Убедитесь, что службы ресторанов и заказов запущены.";
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(int restaurantId, int menuItemId, int quantity, string deliveryAddress)
    {
        if (restaurantId <= 0 || menuItemId <= 0 || quantity <= 0 || string.IsNullOrWhiteSpace(deliveryAddress))
        {
            TempData["Message"] = "Выберите блюдо, укажите корректный адрес доставки и положительное количество.";
            return RedirectToAction(nameof(Index));
        }

        var restaurantClient = _factory.CreateClient("Restaurant");
        var orderClient = _factory.CreateClient("Order");
        var paymentClient = _factory.CreateClient("Payment");

        try
        {
            var item = await restaurantClient.GetFromJsonAsync<MenuItemDto>($"api/menuitems/{menuItemId}");
            if (item is null || item.RestaurantId != restaurantId || !item.IsAvailable)
            {
                TempData["Message"] = "Блюдо недоступно или не относится к выбранному ресторану.";
                return RedirectToAction(nameof(Index));
            }

            var payload = new
            {
                CustomerName = User.Identity?.Name ?? "Customer",
                DeliveryAddress = deliveryAddress.Trim(),
                RestaurantId = restaurantId,
                Items = new[] { new { MenuItemId = menuItemId, Quantity = quantity } }
            };

            using var response = await orderClient.PostAsJsonAsync("api/orders", payload);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                TempData["Message"] = "Не удалось создать заказ: " + error;
                return RedirectToAction(nameof(Index));
            }

            var createdOrder = await response.Content.ReadFromJsonAsync<FoodOrderDto>();
            if (createdOrder is not null)
            {
                var total = item.Price * quantity;
                // The project has no external payment gateway; this creates a Pending payment record only.
                await paymentClient.PostAsJsonAsync("api/payments", new
                {
                    OrderId = createdOrder.Id,
                    Amount = total,
                    Status = "Pending"
                });
            }

            TempData["Message"] = "Ваш заказ успешно создан. Начальный статус оплаты: Pending.";
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "Не удалось подключиться к одной из служб. Убедитесь, что микросервисы запущены.";
        }
        catch (TaskCanceledException)
        {
            TempData["Message"] = "Время ожидания ответа от служб истекло. Попробуйте ещё раз.";
        }

        return RedirectToAction(nameof(Index));
    }
}

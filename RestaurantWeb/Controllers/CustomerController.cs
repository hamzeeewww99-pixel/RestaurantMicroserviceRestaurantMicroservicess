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
    public async Task<IActionResult> PlaceOrder(int restaurantId, string deliveryAddress, List<CartItemInput> items)
    {
        if (restaurantId <= 0 || string.IsNullOrWhiteSpace(deliveryAddress) || items is null || items.Count == 0 || items.Any(i => i.MenuItemId <= 0 || i.Quantity <= 0))
        {
            TempData["Message"] = "Добавьте блюда в корзину и укажите корректный адрес доставки.";
            return RedirectToAction(nameof(Index));
        }

        var restaurantClient = _factory.CreateClient("Restaurant");
        var orderClient = _factory.CreateClient("Order");
        var paymentClient = _factory.CreateClient("Payment");

        try
        {
            var checkedItems = new List<(MenuItemDto Item, int Quantity)>();
            foreach (var cartItem in items)
            {
                var menuItem = await restaurantClient.GetFromJsonAsync<MenuItemDto>($"api/menuitems/{cartItem.MenuItemId}");
                if (menuItem is null || menuItem.RestaurantId != restaurantId || !menuItem.IsAvailable)
                {
                    TempData["Message"] = "Одно из блюд недоступно или не относится к выбранному ресторану.";
                    return RedirectToAction(nameof(Index));
                }
                checkedItems.Add((menuItem, cartItem.Quantity));
            }

            var payload = new
            {
                CustomerName = User.Identity?.Name ?? "Customer",
                DeliveryAddress = deliveryAddress.Trim(),
                RestaurantId = restaurantId,
                Items = checkedItems.Select(x => new { MenuItemId = x.Item.Id, Quantity = x.Quantity }).ToArray()
            };

            using var response = await orderClient.PostAsJsonAsync("api/orders", payload);
            if (!response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Не удалось создать заказ: " + await response.Content.ReadAsStringAsync();
                return RedirectToAction(nameof(Index));
            }

            var createdOrder = await response.Content.ReadFromJsonAsync<FoodOrderDto>();
            if (createdOrder is null)
            {
                TempData["Message"] = "Заказ создан, но не удалось получить его номер.";
                return RedirectToAction(nameof(Index));
            }

            var total = checkedItems.Sum(x => x.Item.Price * x.Quantity);
            try
            {
                using var paymentResponse = await paymentClient.PostAsJsonAsync("api/payments", new
                {
                    OrderId = createdOrder.Id,
                    Amount = total,
                    Status = "Pending"
                });

                TempData["Message"] = paymentResponse.IsSuccessStatusCode
                    ? $"Заказ №{createdOrder.Id} успешно оформлен. Статус оплаты: Pending."
                    : $"Заказ №{createdOrder.Id} создан, но запись об оплате не сохранена: {await paymentResponse.Content.ReadAsStringAsync()}";
            }
            catch (HttpRequestException)
            {
                TempData["Message"] = $"Заказ №{createdOrder.Id} создан. Сервис оплаты временно недоступен.";
            }
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "Не удалось подключиться к одной из служб. Проверьте, запущены ли микросервисы.";
        }
        catch (TaskCanceledException)
        {
            TempData["Message"] = "Истекло время ожидания ответа от служб. Попробуйте ещё раз.";
        }

        return RedirectToAction(nameof(Index));
    }
}

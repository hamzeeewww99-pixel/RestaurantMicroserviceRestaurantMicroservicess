
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantWeb.Models;

namespace RestaurantWeb.Controllers;

[Authorize(Roles = "Courier")]
public class CourierController : Controller
{
    private readonly IHttpClientFactory _factory;
    public CourierController(IHttpClientFactory factory) => _factory = factory;

    private int CourierId => int.TryParse(User.FindFirst("LinkedEntityId")?.Value, out var id) ? id : 1;

    public async Task<IActionResult> Index()
    {
        var courierClient = _factory.CreateClient("Courier");
        var orderClient = _factory.CreateClient("Order");
        var vm = new CourierDashboardViewModel();
        try
        {
            vm.Courier = await courierClient.GetFromJsonAsync<CourierDto>($"api/couriers/{CourierId}");
            var deliveries = await courierClient.GetFromJsonAsync<List<DeliveryDto>>("api/deliveries") ?? new();
            foreach (var delivery in deliveries.Where(d => d.CourierId == CourierId).OrderByDescending(d => d.CreatedAt))
            {
                FoodOrderDto? order = null;
                try { order = await orderClient.GetFromJsonAsync<FoodOrderDto>($"api/orders/{delivery.OrderId}"); }
                catch (HttpRequestException) { }
                vm.Deliveries.Add(new CourierDeliveryViewModel { Delivery = delivery, Order = order });
            }
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "Не удалось связаться со службой курьеров или заказов.";
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDeliveryStatus(int deliveryId, string status)
    {
        var courierClient = _factory.CreateClient("Courier");
        var orderClient = _factory.CreateClient("Order");
        try
        {
            var delivery = await courierClient.GetFromJsonAsync<DeliveryDto>($"api/deliveries/{deliveryId}");
            if (delivery is null || delivery.CourierId != CourierId)
            {
                TempData["Message"] = "Доставка не найдена или не назначена вам.";
                return RedirectToAction(nameof(Index));
            }
            using var deliveryResponse = await courierClient.PutAsJsonAsync($"api/deliveries/{deliveryId}/status", status);
            if (!deliveryResponse.IsSuccessStatusCode)
            {
                TempData["Message"] = "Не удалось обновить статус доставки.";
                return RedirectToAction(nameof(Index));
            }
            using var orderResponse = await orderClient.PutAsJsonAsync($"api/orders/{delivery.OrderId}/status", status);
            TempData["Message"] = orderResponse.IsSuccessStatusCode ? "Статус доставки и заказа обновлён." : "Статус доставки обновлён, но не удалось обновить статус заказа.";
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "Не удалось связаться со службами.";
        }
        return RedirectToAction(nameof(Index));
    }
}

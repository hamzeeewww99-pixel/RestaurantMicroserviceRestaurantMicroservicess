
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using MicroserviceComposite.Contracts;

namespace MicroserviceComposite.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DeliveryOverviewController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public DeliveryOverviewController(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    [HttpGet("{orderId:int}")]
    public async Task<IActionResult> GetOverview(int orderId)
    {
        var client = _httpClientFactory.CreateClient();

        var orderBase = _configuration["ServiceUrls:Order"]!;
        var restaurantBase = _configuration["ServiceUrls:Restaurant"]!;
        var courierBase = _configuration["ServiceUrls:Courier"]!;
        var paymentBase = _configuration["ServiceUrls:Payment"]!;

        try
        {
            // Get the required order
            using var orderResponse =
                await client.GetAsync($"{orderBase}/api/orders/{orderId}");

            if (orderResponse.StatusCode == HttpStatusCode.NotFound)
                return NotFound("Order was not found.");

            orderResponse.EnsureSuccessStatusCode();

            var order =
                await orderResponse.Content.ReadFromJsonAsync<OrderInfo>();

            if (order is null)
                return NotFound("Order was not found.");

            // Get restaurant information
            var restaurant = await GetOptionalAsync<RestaurantInfo>(
                client,
                $"{restaurantBase}/api/restaurants/{order.RestaurantId}");

            // Get courier information if assigned
            CourierInfo? courier = null;

            if (order.CourierId.HasValue)
            {
                courier = await GetOptionalAsync<CourierInfo>(
                    client,
                    $"{courierBase}/api/couriers/{order.CourierId.Value}");
            }

            // Get delivery information
            var delivery = await GetOptionalAsync<DeliveryInfo>(
                client,
                $"{courierBase}/api/deliveries/by-order/{orderId}");

            // Get all payments associated with this order
            var payments =
                await client.GetFromJsonAsync<List<PaymentInfo>>(
                    $"{paymentBase}/api/payments/by-order/{orderId}")
                ?? new List<PaymentInfo>();

            return Ok(new
            {
                Order = order,
                Restaurant = restaurant,
                Courier = courier,
                Delivery = delivery,
                Payments = payments
            });
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new
                {
                    Message = "A downstream microservice could not be reached.",
                    Detail = ex.Message
                });
        }
        catch (TaskCanceledException)
        {
            return StatusCode(
                StatusCodes.Status504GatewayTimeout,
                "A downstream microservice request timed out.");
        }
    }

    private static async Task<T?> GetOptionalAsync<T>(
        HttpClient client,
        string url)
    {
        using var response = await client.GetAsync(url);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return default;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>();
    }
}

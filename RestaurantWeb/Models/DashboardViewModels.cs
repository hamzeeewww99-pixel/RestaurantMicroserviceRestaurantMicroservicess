namespace RestaurantWeb.Models;

public class CustomerDashboardViewModel
{
    public List<RestaurantDto> Restaurants { get; set; } = new();
    public List<FoodOrderDto> Orders { get; set; } = new();
}

public class AdminDashboardViewModel
{
    public RestaurantDto? Restaurant { get; set; }
    public List<MenuItemDto> MenuItems { get; set; } = new();
    public List<FoodOrderDto> Orders { get; set; } = new();
    public List<CourierDto> Couriers { get; set; } = new();
}

public class CourierDeliveryViewModel
{
    public DeliveryDto Delivery { get; set; } = new();
    public FoodOrderDto? Order { get; set; }
}

public class CourierDashboardViewModel
{
    public CourierDto? Courier { get; set; }
    public List<CourierDeliveryViewModel> Deliveries { get; set; } = new();
}

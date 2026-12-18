using Microsoft.AspNetCore.Mvc;

namespace RestaurantWeb.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        return User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value switch
        {
            "Admin" => RedirectToAction("Index", "Admin"),
            "Courier" => RedirectToAction("Index", "Courier"),
            _ => RedirectToAction("Index", "Customer")
        };
    }

    public IActionResult Error() => View();
}

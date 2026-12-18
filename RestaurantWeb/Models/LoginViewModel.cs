
using System.ComponentModel.DataAnnotations;

namespace RestaurantWeb.Models;

public class LoginViewModel
{
    [Required, Display(Name = "Имя пользователя")]
    public string Username { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Display(Name = "Пароль")]
    public string Password { get; set; } = string.Empty;
}

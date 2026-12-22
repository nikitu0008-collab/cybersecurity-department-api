using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class LoginRequest
{
    [Required(ErrorMessage = "Введите email")]
    [RegularExpression(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", ErrorMessage = "Некорректный email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите пароль")]
    public string Password { get; set; } = string.Empty;
}

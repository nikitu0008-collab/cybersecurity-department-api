using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class RegisterRequest
{
    [Required(ErrorMessage = "Укажите email")]
    [RegularExpression(@"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", ErrorMessage = "Некорректный email")]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите пароль")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль должен быть не менее 6 символов")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Повторите пароль")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите имя")]
    [StringLength(150, ErrorMessage = "Имя не должно быть длиннее 150 символов")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(30, ErrorMessage = "Телефон не должен быть длиннее 30 символов")]
    public string? Phone { get; set; }

    [RegularExpression("^(admin|manager)$", ErrorMessage = "Роль должна быть admin или manager")]
    public string? Role { get; set; }
}

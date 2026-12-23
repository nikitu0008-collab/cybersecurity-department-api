using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class RoleUpdateRequest
{
    [Required(ErrorMessage = "Укажите роль")]
    [RegularExpression("^(admin|manager)$", ErrorMessage = "Роль должна быть admin или manager")]
    public string Role { get; set; } = string.Empty;
}

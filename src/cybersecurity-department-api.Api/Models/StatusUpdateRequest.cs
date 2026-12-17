using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class StatusUpdateRequest
{
    [Required(ErrorMessage = "Укажите новый статус")]
    public string Status { get; set; } = string.Empty;

    public string? Result { get; set; }
}

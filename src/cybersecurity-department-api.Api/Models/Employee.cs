using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class Employee
{
    public long Id { get; set; }

    [Required(ErrorMessage = "Укажите ФИО")]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите должность")]
    [StringLength(100)]
    public string Position { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите email")]
    [RegularExpression(@"^\s*[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\s*$", ErrorMessage = "Некорректный email")]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Phone { get; set; }

    public DateOnly? HiredAt { get; set; }

    public DateTime CreatedAt { get; set; }
}

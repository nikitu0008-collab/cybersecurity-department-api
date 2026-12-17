using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class Measure
{
    public long Id { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Укажите уязвимость")]
    public long VulnerabilityId { get; set; }

    public long? AssigneeEmployeeId { get; set; }

    [Required(ErrorMessage = "Укажите название мероприятия")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required(ErrorMessage = "Укажите приоритет")]
    public string Priority { get; set; } = string.Empty;

    public string? Status { get; set; }

    [Required(ErrorMessage = "Укажите срок выполнения")]
    public DateOnly? DueDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }
}

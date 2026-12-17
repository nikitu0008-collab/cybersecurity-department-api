using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class SecurityAudit
{
    public long Id { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Укажите актив")]
    public long AssetId { get; set; }

    public long? AuditorEmployeeId { get; set; }

    [Required(ErrorMessage = "Укажите название проверки")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите тип проверки")]
    public string AuditType { get; set; } = string.Empty;

    public string? Status { get; set; }

    [Required(ErrorMessage = "Укажите плановую дату")]
    public DateOnly? PlannedDate { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? Result { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }
}

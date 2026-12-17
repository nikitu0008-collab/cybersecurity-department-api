using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class Incident
{
    public long Id { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Укажите актив")]
    public long AssetId { get; set; }

    public long? ResponsibleEmployeeId { get; set; }

    [Required(ErrorMessage = "Укажите название инцидента")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required(ErrorMessage = "Укажите критичность")]
    public string Severity { get; set; } = string.Empty;

    public string? Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ClosedAt { get; set; }
}

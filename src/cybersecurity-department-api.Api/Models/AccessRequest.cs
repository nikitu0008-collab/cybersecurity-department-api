using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class AccessRequest
{
    public long Id { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Укажите сотрудника")]
    public long EmployeeId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Укажите актив")]
    public long AssetId { get; set; }

    public long? ApproverEmployeeId { get; set; }

    [Required(ErrorMessage = "Укажите уровень доступа")]
    public string AccessLevel { get; set; } = string.Empty;

    public string? Reason { get; set; }

    public string? Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public DateTime? RevokedAt { get; set; }
}

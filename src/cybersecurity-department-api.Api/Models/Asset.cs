using System.ComponentModel.DataAnnotations;

namespace CybersecurityDepartment.Api.Models;

public class Asset
{
    public long Id { get; set; }

    [Required(ErrorMessage = "Укажите название актива")]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите тип актива")]
    [StringLength(50)]
    public string AssetType { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите критичность")]
    [StringLength(20)]
    public string Criticality { get; set; } = string.Empty;

    [StringLength(45)]
    public string? IpAddress { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }
}

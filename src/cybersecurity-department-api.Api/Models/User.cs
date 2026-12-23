namespace CybersecurityDepartment.Api.Models;

public class User
{
    public long Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string Role { get; set; } = "manager";

    public DateTime CreatedAt { get; set; }
}

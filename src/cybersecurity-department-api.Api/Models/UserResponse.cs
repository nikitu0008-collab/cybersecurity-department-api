namespace CybersecurityDepartment.Api.Models;

public class UserResponse
{
    public long Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string Role { get; set; } = "manager";

    public DateTime CreatedAt { get; set; }
}

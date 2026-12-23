using CybersecurityDepartment.Api.Models;

namespace CybersecurityDepartment.Api.Repositories;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(long id);
    Task<List<User>> GetAllAsync();
    Task<bool> EmailExistsAsync(string email);
    Task<User> CreateAsync(User user);
    Task<User?> UpdateRoleAsync(long id, string role);
    Task<bool> DeleteAsync(long id);
}

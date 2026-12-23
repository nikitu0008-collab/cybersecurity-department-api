using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Repositories;
using CybersecurityDepartment.Api.Validation;
using Npgsql;

namespace CybersecurityDepartment.Api.Services;

public class AuthService
{
    private readonly IUserRepository _users;
    private readonly SessionService _sessions;

    public AuthService(IUserRepository users, SessionService sessions)
    {
        _users = users;
        _sessions = sessions;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var fullName = request.FullName.Trim();
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        var role = DomainValues.Check(request.Role ?? "manager", DomainValues.UserRoles, "role");

        if (request.Password != request.ConfirmPassword)
        {
            throw new ValidationException("Пароли не совпадают");
        }

        if (await _users.EmailExistsAsync(email))
        {
            throw new ConflictException("Пользователь с таким email уже существует");
        }

        var user = new User
        {
            Email = email,
            PasswordHash = PasswordHasher.Hash(request.Password),
            FullName = fullName,
            Phone = phone,
            Role = role
        };

        try
        {
            var created = ToResponse(await _users.CreateAsync(user));
            return new AuthResponse { Token = _sessions.Create(created), User = created };
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Пользователь с таким email уже существует");
        }
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(email);

        if (user == null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Неверный email или пароль");
        }

        var response = ToResponse(user);
        return new AuthResponse { Token = _sessions.Create(response), User = response };
    }

    public async Task<List<UserResponse>> GetUsersAsync(UserResponse currentUser)
    {
        EnsureAdmin(currentUser);
        var users = await _users.GetAllAsync();
        return users.Select(ToResponse).ToList();
    }

    public async Task<UserResponse> ChangeRoleAsync(long id, string role, UserResponse currentUser)
    {
        EnsureAdmin(currentUser);
        role = DomainValues.Check(role, DomainValues.UserRoles, "role");
        if (currentUser.Id == id)
        {
            throw new ConflictException("Нельзя изменить собственную роль");
        }

        var updated = await _users.UpdateRoleAsync(id, role);
        if (updated == null)
        {
            throw new NotFoundException($"Пользователь с id={id} не найден");
        }

        return ToResponse(updated);
    }

    public async Task DeleteUserAsync(long id, UserResponse currentUser)
    {
        EnsureAdmin(currentUser);
        if (currentUser.Id == id)
        {
            throw new ConflictException("Нельзя удалить собственный аккаунт");
        }

        var deleted = await _users.DeleteAsync(id);
        if (!deleted)
        {
            throw new NotFoundException($"Пользователь с id={id} не найден");
        }
    }

    private static void EnsureAdmin(UserResponse currentUser)
    {
        if (currentUser.Role != "admin")
        {
            throw new ForbiddenException("Доступ разрешен только администратору");
        }
    }

    public static UserResponse ToResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Phone = user.Phone,
            Role = user.Role,
            CreatedAt = user.CreatedAt
        };
    }
}

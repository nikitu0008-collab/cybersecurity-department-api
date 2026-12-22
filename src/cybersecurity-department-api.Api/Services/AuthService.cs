using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Repositories;
using Npgsql;

namespace CybersecurityDepartment.Api.Services;

public class AuthService
{
    private readonly UserRepository _users;

    public AuthService(UserRepository users)
    {
        _users = users;
    }

    public async Task<UserResponse> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var fullName = request.FullName.Trim();
        var phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();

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
            Phone = phone
        };

        try
        {
            return ToResponse(await _users.CreateAsync(user));
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Пользователь с таким email уже существует");
        }
    }

    public async Task<UserResponse> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(email);

        if (user == null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Неверный email или пароль");
        }

        return ToResponse(user);
    }

    private static UserResponse ToResponse(User user)
    {
        return new UserResponse
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Phone = user.Phone,
            CreatedAt = user.CreatedAt
        };
    }
}

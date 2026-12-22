using CybersecurityDepartment.Api.Data;
using CybersecurityDepartment.Api.Models;
using Npgsql;

namespace CybersecurityDepartment.Api.Repositories;

public class UserRepository
{
    private const string Columns = "id, email, password_hash, full_name, phone, created_at";

    private readonly Database _database;

    public UserRepository(Database database)
    {
        _database = database;
    }

    private static User Map(NpgsqlDataReader reader)
    {
        return new User
        {
            Id = reader.GetInt64(0),
            Email = reader.GetString(1),
            PasswordHash = reader.GetString(2),
            FullName = reader.GetString(3),
            Phone = reader.IsDBNull(4) ? null : reader.GetString(4),
            CreatedAt = reader.GetDateTime(5)
        };
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT {Columns} FROM users WHERE email = @email;", connection);
        command.Parameters.AddWithValue("email", email);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS(SELECT 1 FROM users WHERE email = @email);", connection);
        command.Parameters.AddWithValue("email", email);

        return (bool)(await command.ExecuteScalarAsync() ?? false);
    }

    public async Task<User> CreateAsync(User user)
    {
        const string sql = """
            INSERT INTO users (email, password_hash, full_name, phone)
            VALUES (@email, @password_hash, @full_name, @phone)
            RETURNING id, email, password_hash, full_name, phone, created_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("email", user.Email);
        command.Parameters.AddWithValue("password_hash", user.PasswordHash);
        command.Parameters.AddWithValue("full_name", user.FullName);
        command.Parameters.AddWithValue("phone", (object?)user.Phone ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return Map(reader);
    }
}

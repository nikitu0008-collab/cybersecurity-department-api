using CybersecurityDepartment.Api.Data;
using CybersecurityDepartment.Api.Models;
using Npgsql;

namespace CybersecurityDepartment.Api.Repositories;

public class EmployeeRepository
{
    private const string Columns = "id, full_name, position, email, phone, hired_at, created_at";

    private readonly Database _database;

    public EmployeeRepository(Database database)
    {
        _database = database;
    }

    private static Employee Map(NpgsqlDataReader reader)
    {
        return new Employee
        {
            Id = reader.GetInt64(0),
            FullName = reader.GetString(1),
            Position = reader.GetString(2),
            Email = reader.GetString(3),
            Phone = reader.IsDBNull(4) ? null : reader.GetString(4),
            HiredAt = reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5),
            CreatedAt = reader.GetDateTime(6)
        };
    }

    public async Task<List<Employee>> GetAllAsync(string? search)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {Columns}
            FROM employees
            WHERE @search = ''
               OR full_name ILIKE '%' || @search || '%'
               OR position ILIKE '%' || @search || '%'
            ORDER BY id;
            """, connection);
        command.Parameters.AddWithValue("search", search?.Trim() ?? string.Empty);

        var employees = new List<Employee>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            employees.Add(Map(reader));
        }

        return employees;
    }

    public async Task<Employee?> GetByIdAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT {Columns} FROM employees WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<Employee> CreateAsync(Employee employee)
    {
        const string sql = """
            INSERT INTO employees (full_name, position, email, phone, hired_at)
            VALUES (@full_name, @position, @email, @phone, COALESCE(@hired_at::date, CURRENT_DATE))
            RETURNING id, full_name, position, email, phone, hired_at, created_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("full_name", employee.FullName);
        command.Parameters.AddWithValue("position", employee.Position);
        command.Parameters.AddWithValue("email", employee.Email);
        command.Parameters.AddWithValue("phone", (object?)employee.Phone ?? DBNull.Value);
        command.Parameters.AddWithValue("hired_at", (object?)employee.HiredAt ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return Map(reader);
    }

    public async Task<Employee?> UpdateAsync(Employee employee)
    {
        const string sql = """
            UPDATE employees
            SET full_name = @full_name,
                position = @position,
                email = @email,
                phone = @phone,
                hired_at = COALESCE(@hired_at::date, hired_at)
            WHERE id = @id
            RETURNING id, full_name, position, email, phone, hired_at, created_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", employee.Id);
        command.Parameters.AddWithValue("full_name", employee.FullName);
        command.Parameters.AddWithValue("position", employee.Position);
        command.Parameters.AddWithValue("email", employee.Email);
        command.Parameters.AddWithValue("phone", (object?)employee.Phone ?? DBNull.Value);
        command.Parameters.AddWithValue("hired_at", (object?)employee.HiredAt ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<bool> DeleteAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand("DELETE FROM employees WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> ExistsAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS(SELECT 1 FROM employees WHERE id = @id);", connection);
        command.Parameters.AddWithValue("id", id);
        return (bool)(await command.ExecuteScalarAsync() ?? false);
    }

    public async Task<bool> EmailExistsAsync(string email, long? excludeId)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS(SELECT 1 FROM employees WHERE lower(email) = lower(@email) AND id <> @exclude_id);", connection);
        command.Parameters.AddWithValue("email", email);
        command.Parameters.AddWithValue("exclude_id", excludeId ?? 0);
        return (bool)(await command.ExecuteScalarAsync() ?? false);
    }
}

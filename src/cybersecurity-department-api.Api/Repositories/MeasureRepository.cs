using CybersecurityDepartment.Api.Data;
using CybersecurityDepartment.Api.Models;
using Npgsql;

namespace CybersecurityDepartment.Api.Repositories;

public class MeasureRepository
{
    private const string Columns = "id, vulnerability_id, assignee_employee_id, title, description, priority, status, due_date, created_at, completed_at";

    private readonly Database _database;

    public MeasureRepository(Database database)
    {
        _database = database;
    }

    private static Measure Map(NpgsqlDataReader reader)
    {
        return new Measure
        {
            Id = reader.GetInt64(0),
            VulnerabilityId = reader.GetInt64(1),
            AssigneeEmployeeId = reader.IsDBNull(2) ? null : reader.GetInt64(2),
            Title = reader.GetString(3),
            Description = reader.IsDBNull(4) ? null : reader.GetString(4),
            Priority = reader.GetString(5),
            Status = reader.GetString(6),
            DueDate = reader.GetFieldValue<DateOnly>(7),
            CreatedAt = reader.GetDateTime(8),
            CompletedAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9)
        };
    }

    public async Task<List<Measure>> GetAllAsync(string? status, string? priority, long? employeeId, long? vulnerabilityId)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {Columns}
            FROM measures
            WHERE (@status = '' OR status = @status)
              AND (@priority = '' OR priority = @priority)
              AND (@employee_id = 0 OR assignee_employee_id = @employee_id)
              AND (@vulnerability_id = 0 OR vulnerability_id = @vulnerability_id)
            ORDER BY id;
            """, connection);
        command.Parameters.AddWithValue("status", status?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("priority", priority?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("employee_id", employeeId ?? 0);
        command.Parameters.AddWithValue("vulnerability_id", vulnerabilityId ?? 0);

        var measures = new List<Measure>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            measures.Add(Map(reader));
        }

        return measures;
    }

    public async Task<Measure?> GetByIdAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT {Columns} FROM measures WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<Measure> CreateAsync(Measure measure)
    {
        const string sql = """
            INSERT INTO measures (vulnerability_id, assignee_employee_id, title, description, priority, status, due_date)
            VALUES (@vulnerability_id, @assignee_employee_id, @title, @description, @priority, 'planned', @due_date)
            RETURNING id, vulnerability_id, assignee_employee_id, title, description, priority, status, due_date, created_at, completed_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("vulnerability_id", measure.VulnerabilityId);
        command.Parameters.AddWithValue("assignee_employee_id", (object?)measure.AssigneeEmployeeId ?? DBNull.Value);
        command.Parameters.AddWithValue("title", measure.Title);
        command.Parameters.AddWithValue("description", (object?)measure.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("priority", measure.Priority);
        command.Parameters.AddWithValue("due_date", measure.DueDate!.Value);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return Map(reader);
    }

    public async Task<Measure?> UpdateAsync(Measure measure)
    {
        const string sql = """
            UPDATE measures
            SET vulnerability_id = @vulnerability_id,
                assignee_employee_id = @assignee_employee_id,
                title = @title,
                description = @description,
                priority = @priority,
                due_date = @due_date
            WHERE id = @id
            RETURNING id, vulnerability_id, assignee_employee_id, title, description, priority, status, due_date, created_at, completed_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", measure.Id);
        command.Parameters.AddWithValue("vulnerability_id", measure.VulnerabilityId);
        command.Parameters.AddWithValue("assignee_employee_id", (object?)measure.AssigneeEmployeeId ?? DBNull.Value);
        command.Parameters.AddWithValue("title", measure.Title);
        command.Parameters.AddWithValue("description", (object?)measure.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("priority", measure.Priority);
        command.Parameters.AddWithValue("due_date", measure.DueDate!.Value);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<Measure?> ChangeStatusAsync(long id, string status)
    {
        const string sql = """
            UPDATE measures
            SET status = @status,
                completed_at = CASE WHEN @status = 'done' THEN COALESCE(completed_at, NOW()) ELSE NULL END
            WHERE id = @id
            RETURNING id, vulnerability_id, assignee_employee_id, title, description, priority, status, due_date, created_at, completed_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("status", status);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<bool> DeleteAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand("DELETE FROM measures WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync() > 0;
    }
}

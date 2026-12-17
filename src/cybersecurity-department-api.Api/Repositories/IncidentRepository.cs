using CybersecurityDepartment.Api.Data;
using CybersecurityDepartment.Api.Models;
using Npgsql;

namespace CybersecurityDepartment.Api.Repositories;

public class IncidentRepository
{
    private const string Columns = "id, asset_id, responsible_employee_id, title, description, severity, status, created_at, closed_at";

    private readonly Database _database;

    public IncidentRepository(Database database)
    {
        _database = database;
    }

    private static Incident Map(NpgsqlDataReader reader)
    {
        return new Incident
        {
            Id = reader.GetInt64(0),
            AssetId = reader.GetInt64(1),
            ResponsibleEmployeeId = reader.IsDBNull(2) ? null : reader.GetInt64(2),
            Title = reader.GetString(3),
            Description = reader.IsDBNull(4) ? null : reader.GetString(4),
            Severity = reader.GetString(5),
            Status = reader.GetString(6),
            CreatedAt = reader.GetDateTime(7),
            ClosedAt = reader.IsDBNull(8) ? null : reader.GetDateTime(8)
        };
    }

    public async Task<List<Incident>> GetAllAsync(string? status, string? severity, long? assetId, long? employeeId)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {Columns}
            FROM incidents
            WHERE (@status = '' OR status = @status)
              AND (@severity = '' OR severity = @severity)
              AND (@asset_id = 0 OR asset_id = @asset_id)
              AND (@employee_id = 0 OR responsible_employee_id = @employee_id)
            ORDER BY id;
            """, connection);
        command.Parameters.AddWithValue("status", status?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("severity", severity?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("asset_id", assetId ?? 0);
        command.Parameters.AddWithValue("employee_id", employeeId ?? 0);

        var incidents = new List<Incident>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            incidents.Add(Map(reader));
        }

        return incidents;
    }

    public async Task<Incident?> GetByIdAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT {Columns} FROM incidents WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<Incident> CreateAsync(Incident incident)
    {
        const string sql = """
            INSERT INTO incidents (asset_id, responsible_employee_id, title, description, severity, status)
            VALUES (@asset_id, @responsible_employee_id, @title, @description, @severity, 'new')
            RETURNING id, asset_id, responsible_employee_id, title, description, severity, status, created_at, closed_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("asset_id", incident.AssetId);
        command.Parameters.AddWithValue("responsible_employee_id", (object?)incident.ResponsibleEmployeeId ?? DBNull.Value);
        command.Parameters.AddWithValue("title", incident.Title);
        command.Parameters.AddWithValue("description", (object?)incident.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("severity", incident.Severity);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return Map(reader);
    }

    public async Task<Incident?> UpdateAsync(Incident incident)
    {
        const string sql = """
            UPDATE incidents
            SET asset_id = @asset_id,
                responsible_employee_id = @responsible_employee_id,
                title = @title,
                description = @description,
                severity = @severity
            WHERE id = @id
            RETURNING id, asset_id, responsible_employee_id, title, description, severity, status, created_at, closed_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", incident.Id);
        command.Parameters.AddWithValue("asset_id", incident.AssetId);
        command.Parameters.AddWithValue("responsible_employee_id", (object?)incident.ResponsibleEmployeeId ?? DBNull.Value);
        command.Parameters.AddWithValue("title", incident.Title);
        command.Parameters.AddWithValue("description", (object?)incident.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("severity", incident.Severity);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<Incident?> ChangeStatusAsync(long id, string status)
    {
        const string sql = """
            UPDATE incidents
            SET status = @status,
                closed_at = CASE WHEN @status = 'closed' THEN NOW() ELSE NULL END
            WHERE id = @id
            RETURNING id, asset_id, responsible_employee_id, title, description, severity, status, created_at, closed_at;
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
        await using var command = new NpgsqlCommand("DELETE FROM incidents WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync() > 0;
    }
}

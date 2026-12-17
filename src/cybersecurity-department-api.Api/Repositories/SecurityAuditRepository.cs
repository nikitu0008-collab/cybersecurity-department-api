using CybersecurityDepartment.Api.Data;
using CybersecurityDepartment.Api.Models;
using Npgsql;

namespace CybersecurityDepartment.Api.Repositories;

public class SecurityAuditRepository
{
    private const string Columns = "id, asset_id, auditor_employee_id, title, audit_type, status, planned_date, completed_at, result, description, created_at";

    private readonly Database _database;

    public SecurityAuditRepository(Database database)
    {
        _database = database;
    }

    private static SecurityAudit Map(NpgsqlDataReader reader)
    {
        return new SecurityAudit
        {
            Id = reader.GetInt64(0),
            AssetId = reader.GetInt64(1),
            AuditorEmployeeId = reader.IsDBNull(2) ? null : reader.GetInt64(2),
            Title = reader.GetString(3),
            AuditType = reader.GetString(4),
            Status = reader.GetString(5),
            PlannedDate = reader.GetFieldValue<DateOnly>(6),
            CompletedAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
            Result = reader.IsDBNull(8) ? null : reader.GetString(8),
            Description = reader.IsDBNull(9) ? null : reader.GetString(9),
            CreatedAt = reader.GetDateTime(10)
        };
    }

    public async Task<List<SecurityAudit>> GetAllAsync(string? status, string? auditType, long? assetId, long? auditorId)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {Columns}
            FROM security_audits
            WHERE (@status = '' OR status = @status)
              AND (@audit_type = '' OR audit_type = @audit_type)
              AND (@asset_id = 0 OR asset_id = @asset_id)
              AND (@auditor_id = 0 OR auditor_employee_id = @auditor_id)
            ORDER BY id;
            """, connection);
        command.Parameters.AddWithValue("status", status?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("audit_type", auditType?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("asset_id", assetId ?? 0);
        command.Parameters.AddWithValue("auditor_id", auditorId ?? 0);

        var audits = new List<SecurityAudit>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            audits.Add(Map(reader));
        }

        return audits;
    }

    public async Task<SecurityAudit?> GetByIdAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT {Columns} FROM security_audits WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<SecurityAudit> CreateAsync(SecurityAudit audit)
    {
        const string sql = """
            INSERT INTO security_audits (asset_id, auditor_employee_id, title, audit_type, status, planned_date, description)
            VALUES (@asset_id, @auditor_employee_id, @title, @audit_type, 'planned', @planned_date, @description)
            RETURNING id, asset_id, auditor_employee_id, title, audit_type, status, planned_date, completed_at, result, description, created_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("asset_id", audit.AssetId);
        command.Parameters.AddWithValue("auditor_employee_id", (object?)audit.AuditorEmployeeId ?? DBNull.Value);
        command.Parameters.AddWithValue("title", audit.Title);
        command.Parameters.AddWithValue("audit_type", audit.AuditType);
        command.Parameters.AddWithValue("planned_date", audit.PlannedDate!.Value);
        command.Parameters.AddWithValue("description", (object?)audit.Description ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return Map(reader);
    }

    public async Task<SecurityAudit?> UpdateAsync(SecurityAudit audit)
    {
        const string sql = """
            UPDATE security_audits
            SET asset_id = @asset_id,
                auditor_employee_id = @auditor_employee_id,
                title = @title,
                audit_type = @audit_type,
                planned_date = @planned_date,
                description = @description
            WHERE id = @id
            RETURNING id, asset_id, auditor_employee_id, title, audit_type, status, planned_date, completed_at, result, description, created_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", audit.Id);
        command.Parameters.AddWithValue("asset_id", audit.AssetId);
        command.Parameters.AddWithValue("auditor_employee_id", (object?)audit.AuditorEmployeeId ?? DBNull.Value);
        command.Parameters.AddWithValue("title", audit.Title);
        command.Parameters.AddWithValue("audit_type", audit.AuditType);
        command.Parameters.AddWithValue("planned_date", audit.PlannedDate!.Value);
        command.Parameters.AddWithValue("description", (object?)audit.Description ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<SecurityAudit?> ChangeStatusAsync(long id, string status, string? result)
    {
        string sql;
        if (status == "completed")
        {
            sql = """
                UPDATE security_audits
                SET status = 'completed',
                    completed_at = NOW(),
                    result = @result
                WHERE id = @id
                RETURNING id, asset_id, auditor_employee_id, title, audit_type, status, planned_date, completed_at, result, description, created_at;
                """;
        }
        else if (status == "canceled")
        {
            sql = """
                UPDATE security_audits
                SET status = 'canceled',
                    completed_at = NULL,
                    result = NULL
                WHERE id = @id
                RETURNING id, asset_id, auditor_employee_id, title, audit_type, status, planned_date, completed_at, result, description, created_at;
                """;
        }
        else
        {
            sql = """
                UPDATE security_audits
                SET status = @status,
                    completed_at = NULL,
                    result = NULL
                WHERE id = @id
                RETURNING id, asset_id, auditor_employee_id, title, audit_type, status, planned_date, completed_at, result, description, created_at;
                """;
        }

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        if (status == "completed")
        {
            command.Parameters.AddWithValue("result", (object?)result ?? DBNull.Value);
        }
        else if (status != "canceled")
        {
            command.Parameters.AddWithValue("status", status);
        }

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<bool> DeleteAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand("DELETE FROM security_audits WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync() > 0;
    }
}

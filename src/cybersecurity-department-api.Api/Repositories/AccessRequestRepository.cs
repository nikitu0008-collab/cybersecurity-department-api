using CybersecurityDepartment.Api.Data;
using CybersecurityDepartment.Api.Models;
using Npgsql;

namespace CybersecurityDepartment.Api.Repositories;

public class AccessRequestRepository
{
    private const string Columns = "id, employee_id, asset_id, approver_employee_id, access_level, status, reason, created_at, reviewed_at, revoked_at";

    private readonly Database _database;

    public AccessRequestRepository(Database database)
    {
        _database = database;
    }

    private static AccessRequest Map(NpgsqlDataReader reader)
    {
        return new AccessRequest
        {
            Id = reader.GetInt64(0),
            EmployeeId = reader.GetInt64(1),
            AssetId = reader.GetInt64(2),
            ApproverEmployeeId = reader.IsDBNull(3) ? null : reader.GetInt64(3),
            AccessLevel = reader.GetString(4),
            Status = reader.GetString(5),
            Reason = reader.IsDBNull(6) ? null : reader.GetString(6),
            CreatedAt = reader.GetDateTime(7),
            ReviewedAt = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
            RevokedAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9)
        };
    }

    public async Task<List<AccessRequest>> GetAllAsync(string? status, long? employeeId, long? assetId, string? accessLevel)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {Columns}
            FROM access_requests
            WHERE (@status = '' OR status = @status)
              AND (@employee_id = 0 OR employee_id = @employee_id)
              AND (@asset_id = 0 OR asset_id = @asset_id)
              AND (@access_level = '' OR access_level = @access_level)
            ORDER BY id;
            """, connection);
        command.Parameters.AddWithValue("status", status?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("employee_id", employeeId ?? 0);
        command.Parameters.AddWithValue("asset_id", assetId ?? 0);
        command.Parameters.AddWithValue("access_level", accessLevel?.Trim() ?? string.Empty);

        var requests = new List<AccessRequest>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            requests.Add(Map(reader));
        }

        return requests;
    }

    public async Task<AccessRequest?> GetByIdAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT {Columns} FROM access_requests WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<AccessRequest> CreateAsync(AccessRequest request)
    {
        const string sql = """
            INSERT INTO access_requests (employee_id, asset_id, approver_employee_id, access_level, status, reason)
            VALUES (@employee_id, @asset_id, @approver_employee_id, @access_level, 'pending', @reason)
            RETURNING id, employee_id, asset_id, approver_employee_id, access_level, status, reason, created_at, reviewed_at, revoked_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("employee_id", request.EmployeeId);
        command.Parameters.AddWithValue("asset_id", request.AssetId);
        command.Parameters.AddWithValue("approver_employee_id", (object?)request.ApproverEmployeeId ?? DBNull.Value);
        command.Parameters.AddWithValue("access_level", request.AccessLevel);
        command.Parameters.AddWithValue("reason", (object?)request.Reason ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return Map(reader);
    }

    public async Task<AccessRequest?> UpdateAsync(AccessRequest request)
    {
        const string sql = """
            UPDATE access_requests
            SET employee_id = @employee_id,
                asset_id = @asset_id,
                approver_employee_id = @approver_employee_id,
                access_level = @access_level,
                reason = @reason
            WHERE id = @id
            RETURNING id, employee_id, asset_id, approver_employee_id, access_level, status, reason, created_at, reviewed_at, revoked_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", request.Id);
        command.Parameters.AddWithValue("employee_id", request.EmployeeId);
        command.Parameters.AddWithValue("asset_id", request.AssetId);
        command.Parameters.AddWithValue("approver_employee_id", (object?)request.ApproverEmployeeId ?? DBNull.Value);
        command.Parameters.AddWithValue("access_level", request.AccessLevel);
        command.Parameters.AddWithValue("reason", (object?)request.Reason ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<AccessRequest?> ChangeStatusAsync(long id, string status)
    {
        var sql = status == "revoked"
            ? """
              UPDATE access_requests
              SET status = 'revoked',
                  revoked_at = NOW()
              WHERE id = @id
              RETURNING id, employee_id, asset_id, approver_employee_id, access_level, status, reason, created_at, reviewed_at, revoked_at;
              """
            : """
              UPDATE access_requests
              SET status = @status,
                  reviewed_at = NOW(),
                  revoked_at = NULL
              WHERE id = @id
              RETURNING id, employee_id, asset_id, approver_employee_id, access_level, status, reason, created_at, reviewed_at, revoked_at;
              """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        if (status != "revoked")
        {
            command.Parameters.AddWithValue("status", status);
        }

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<bool> DeleteAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand("DELETE FROM access_requests WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync() > 0;
    }
}

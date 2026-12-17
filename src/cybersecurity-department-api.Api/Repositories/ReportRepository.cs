using CybersecurityDepartment.Api.Data;
using Npgsql;

namespace CybersecurityDepartment.Api.Repositories;

public class ReportRepository
{
    private readonly Database _database;

    public ReportRepository(Database database)
    {
        _database = database;
    }

    private async Task<List<Dictionary<string, object?>>> QueryAsync(
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var parameter in parameters)
        {
            command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        }

        var rows = new List<Dictionary<string, object?>>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>();
            for (var i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }

            rows.Add(row);
        }

        return rows;
    }

    public Task<List<Dictionary<string, object?>>> GetOpenVulnerabilitiesAsync()
    {
        const string sql = """
            SELECT a.id AS asset_id,
                   a.name AS asset_name,
                   v.severity,
                   COUNT(*)::bigint AS open_vulnerabilities
            FROM vulnerabilities v
            JOIN assets a ON a.id = v.asset_id
            WHERE v.status IN ('open', 'in_progress')
            GROUP BY a.id, a.name, v.severity
            ORDER BY a.name, v.severity;
            """;

        return QueryAsync(sql);
    }

    public Task<List<Dictionary<string, object?>>> GetIncidentsByStatusAsync(DateOnly? from, DateOnly? to)
    {
        const string sql = """
            SELECT status,
                   COUNT(*)::bigint AS incidents_count
            FROM incidents
            WHERE created_at::date >= @from_date
              AND created_at::date <= @to_date
            GROUP BY status
            ORDER BY status;
            """;

        return QueryAsync(sql,
            ("from_date", from ?? DateOnly.MinValue),
            ("to_date", to ?? DateOnly.MaxValue));
    }

    public Task<List<Dictionary<string, object?>>> GetOverdueMeasuresAsync()
    {
        const string sql = """
            SELECT m.id,
                   m.title AS measure_title,
                   m.due_date,
                   m.status,
                   v.title AS vulnerability_title,
                   e.full_name AS assignee
            FROM measures m
            JOIN vulnerabilities v ON v.id = m.vulnerability_id
            LEFT JOIN employees e ON e.id = m.assignee_employee_id
            WHERE m.status <> 'done'
              AND m.due_date < CURRENT_DATE
            ORDER BY m.due_date;
            """;

        return QueryAsync(sql);
    }

    public Task<List<Dictionary<string, object?>>> GetCriticalAssetsAsync()
    {
        const string sql = """
            SELECT a.id AS asset_id,
                   a.name AS asset_name,
                   a.asset_type,
                   a.criticality,
                   COUNT(v.id)::bigint AS high_critical_open_vulnerabilities
            FROM assets a
            JOIN vulnerabilities v ON v.asset_id = a.id
            WHERE v.status IN ('open', 'in_progress')
              AND v.severity IN ('high', 'critical')
            GROUP BY a.id, a.name, a.asset_type, a.criticality
            HAVING COUNT(v.id) > 0
            ORDER BY a.name;
            """;

        return QueryAsync(sql);
    }

    public Task<List<Dictionary<string, object?>>> GetEmployeeWorkloadAsync()
    {
        const string sql = """
            SELECT e.id AS employee_id,
                   e.full_name,
                   e.position,
                   COUNT(DISTINCT i.id)::bigint AS incidents_count,
                   COUNT(DISTINCT m.id)::bigint AS measures_count
            FROM employees e
            LEFT JOIN incidents i ON i.responsible_employee_id = e.id
            LEFT JOIN measures m ON m.assignee_employee_id = e.id
            GROUP BY e.id, e.full_name, e.position
            ORDER BY e.full_name;
            """;

        return QueryAsync(sql);
    }

    public Task<List<Dictionary<string, object?>>> GetActiveAccessesAsync()
    {
        const string sql = """
            SELECT ar.id AS access_request_id,
                   e.full_name AS employee,
                   a.name AS asset,
                   ar.access_level,
                   ar.reviewed_at
            FROM access_requests ar
            JOIN employees e ON e.id = ar.employee_id
            JOIN assets a ON a.id = ar.asset_id
            WHERE ar.status = 'approved'
              AND ar.revoked_at IS NULL
            ORDER BY e.full_name, a.name;
            """;

        return QueryAsync(sql);
    }

    public Task<List<Dictionary<string, object?>>> GetAuditsByResultAsync(DateOnly? from, DateOnly? to)
    {
        const string sql = """
            SELECT status,
                   result,
                   COUNT(*)::bigint AS audits_count
            FROM security_audits
            WHERE planned_date >= @from_date
              AND planned_date <= @to_date
            GROUP BY status, result
            ORDER BY status, result;
            """;

        return QueryAsync(sql,
            ("from_date", from ?? DateOnly.MinValue),
            ("to_date", to ?? DateOnly.MaxValue));
    }
}

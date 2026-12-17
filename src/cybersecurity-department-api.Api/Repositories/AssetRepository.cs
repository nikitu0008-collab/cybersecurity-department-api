using CybersecurityDepartment.Api.Data;
using CybersecurityDepartment.Api.Models;
using Npgsql;

namespace CybersecurityDepartment.Api.Repositories;

public class AssetRepository
{
    private const string Columns = "id, name, asset_type, criticality, ip_address, description, created_at";

    private readonly Database _database;

    public AssetRepository(Database database)
    {
        _database = database;
    }

    private static Asset Map(NpgsqlDataReader reader)
    {
        return new Asset
        {
            Id = reader.GetInt64(0),
            Name = reader.GetString(1),
            AssetType = reader.GetString(2),
            Criticality = reader.GetString(3),
            IpAddress = reader.IsDBNull(4) ? null : reader.GetString(4),
            Description = reader.IsDBNull(5) ? null : reader.GetString(5),
            CreatedAt = reader.GetDateTime(6)
        };
    }

    public async Task<List<Asset>> GetAllAsync(string? type, string? criticality, string? search)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"""
            SELECT {Columns}
            FROM assets
            WHERE (@type = '' OR asset_type = @type)
              AND (@criticality = '' OR criticality = @criticality)
              AND (@search = ''
                   OR name ILIKE '%' || @search || '%'
                   OR COALESCE(ip_address, '') ILIKE '%' || @search || '%')
            ORDER BY id;
            """, connection);
        command.Parameters.AddWithValue("type", type?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("criticality", criticality?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("search", search?.Trim() ?? string.Empty);

        var assets = new List<Asset>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            assets.Add(Map(reader));
        }

        return assets;
    }

    public async Task<Asset?> GetByIdAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            $"SELECT {Columns} FROM assets WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<Asset> CreateAsync(Asset asset)
    {
        const string sql = """
            INSERT INTO assets (name, asset_type, criticality, ip_address, description)
            VALUES (@name, @asset_type, @criticality, @ip_address, @description)
            RETURNING id, name, asset_type, criticality, ip_address, description, created_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("name", asset.Name);
        command.Parameters.AddWithValue("asset_type", asset.AssetType);
        command.Parameters.AddWithValue("criticality", asset.Criticality);
        command.Parameters.AddWithValue("ip_address", (object?)asset.IpAddress ?? DBNull.Value);
        command.Parameters.AddWithValue("description", (object?)asset.Description ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return Map(reader);
    }

    public async Task<Asset?> UpdateAsync(Asset asset)
    {
        const string sql = """
            UPDATE assets
            SET name = @name,
                asset_type = @asset_type,
                criticality = @criticality,
                ip_address = @ip_address,
                description = @description
            WHERE id = @id
            RETURNING id, name, asset_type, criticality, ip_address, description, created_at;
            """;

        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", asset.Id);
        command.Parameters.AddWithValue("name", asset.Name);
        command.Parameters.AddWithValue("asset_type", asset.AssetType);
        command.Parameters.AddWithValue("criticality", asset.Criticality);
        command.Parameters.AddWithValue("ip_address", (object?)asset.IpAddress ?? DBNull.Value);
        command.Parameters.AddWithValue("description", (object?)asset.Description ?? DBNull.Value);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    public async Task<bool> DeleteAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand("DELETE FROM assets WHERE id = @id;", connection);
        command.Parameters.AddWithValue("id", id);
        return await command.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> ExistsAsync(long id)
    {
        await using var connection = await _database.OpenConnectionAsync();
        await using var command = new NpgsqlCommand(
            "SELECT EXISTS(SELECT 1 FROM assets WHERE id = @id);", connection);
        command.Parameters.AddWithValue("id", id);
        return (bool)(await command.ExecuteScalarAsync() ?? false);
    }
}

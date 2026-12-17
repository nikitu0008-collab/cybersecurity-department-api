using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Repositories;
using CybersecurityDepartment.Api.Validation;
using Npgsql;

namespace CybersecurityDepartment.Api.Services;

public class AssetService
{
    private readonly AssetRepository _assets;

    public AssetService(AssetRepository assets)
    {
        _assets = assets;
    }

    public async Task<List<Asset>> GetAllAsync(string? type, string? criticality, string? search)
    {
        type = DomainValues.CheckOptional(type, DomainValues.AssetTypes, "type");
        criticality = DomainValues.CheckOptional(criticality, DomainValues.Criticalities, "criticality");
        return await _assets.GetAllAsync(type, criticality, search);
    }

    public async Task<Asset> GetByIdAsync(long id)
    {
        var asset = await _assets.GetByIdAsync(id);
        if (asset == null)
        {
            throw new NotFoundException($"Актив с id={id} не найден");
        }

        return asset;
    }

    public async Task<Asset> CreateAsync(Asset asset)
    {
        Prepare(asset);
        return await _assets.CreateAsync(asset);
    }

    public async Task<Asset> UpdateAsync(long id, Asset asset)
    {
        await GetByIdAsync(id);
        Prepare(asset);
        asset.Id = id;

        var updated = await _assets.UpdateAsync(asset);
        if (updated == null)
        {
            throw new NotFoundException($"Актив с id={id} не найден");
        }

        return updated;
    }

    public async Task DeleteAsync(long id)
    {
        try
        {
            var deleted = await _assets.DeleteAsync(id);
            if (!deleted)
            {
                throw new NotFoundException($"Актив с id={id} не найден");
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ConflictException("Актив используется в других записях и не может быть удалён");
        }
    }

    private static void Prepare(Asset asset)
    {
        asset.Name = asset.Name.Trim();
        asset.AssetType = DomainValues.Check(asset.AssetType, DomainValues.AssetTypes, "assetType");
        asset.Criticality = DomainValues.Check(asset.Criticality, DomainValues.Criticalities, "criticality");
        asset.IpAddress = string.IsNullOrWhiteSpace(asset.IpAddress) ? null : asset.IpAddress.Trim();
        asset.Description = string.IsNullOrWhiteSpace(asset.Description) ? null : asset.Description.Trim();
    }
}

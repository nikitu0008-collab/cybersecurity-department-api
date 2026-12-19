using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Repositories;
using CybersecurityDepartment.Api.Validation;

namespace CybersecurityDepartment.Api.Services;

public class IncidentService
{
    private readonly IncidentRepository _incidents;
    private readonly AssetRepository _assets;
    private readonly EmployeeRepository _employees;

    public IncidentService(IncidentRepository incidents, AssetRepository assets, EmployeeRepository employees)
    {
        _incidents = incidents;
        _assets = assets;
        _employees = employees;
    }

    public async Task<List<Incident>> GetAllAsync(
        string? status, string? severity, long? assetId, long? employeeId)
    {
        status = DomainValues.CheckOptional(status, DomainValues.IncidentStatuses, "status");
        severity = DomainValues.CheckOptional(severity, DomainValues.Criticalities, "severity");
        DomainValues.CheckId(assetId, "assetId");
        DomainValues.CheckId(employeeId, "employeeId");
        return await _incidents.GetAllAsync(status, severity, assetId, employeeId);
    }

    public async Task<Incident> GetByIdAsync(long id)
    {
        var incident = await _incidents.GetByIdAsync(id);
        if (incident == null)
        {
            throw new NotFoundException($"Инцидент с id={id} не найден");
        }

        return incident;
    }

    public async Task<Incident> CreateAsync(Incident incident)
    {
        await PrepareAsync(incident);
        return await _incidents.CreateAsync(incident);
    }

    public async Task<Incident> UpdateAsync(long id, Incident incident)
    {
        await GetByIdAsync(id);
        await PrepareAsync(incident);
        incident.Id = id;

        var updated = await _incidents.UpdateAsync(incident);
        if (updated == null)
        {
            throw new NotFoundException($"Инцидент с id={id} не найден");
        }

        return updated;
    }

    public async Task<Incident> ChangeStatusAsync(long id, StatusUpdateRequest request)
    {
        var incident = await GetByIdAsync(id);
        var status = DomainValues.Check(request.Status, DomainValues.IncidentStatuses, "status");

        var allowed = incident.Status switch
        {
            "new" => status == "investigating",
            "investigating" => status is "contained" or "resolved",
            "contained" => status == "resolved",
            "resolved" => status == "closed",
            _ => false
        };

        if (!allowed)
        {
            throw new ConflictException(
                $"Нельзя перевести инцидент из статуса «{incident.Status}» в «{status}»");
        }

        var updated = await _incidents.ChangeStatusAsync(id, status);
        if (updated == null)
        {
            throw new NotFoundException($"Инцидент с id={id} не найден");
        }

        return updated;
    }

    public async Task DeleteAsync(long id)
    {
        var deleted = await _incidents.DeleteAsync(id);
        if (!deleted)
        {
            throw new NotFoundException($"Инцидент с id={id} не найден");
        }
    }

    private async Task PrepareAsync(Incident incident)
    {
        if (!await _assets.ExistsAsync(incident.AssetId))
        {
            throw new ValidationException($"Актив с id={incident.AssetId} не найден");
        }

        if (incident.ResponsibleEmployeeId.HasValue &&
            !await _employees.ExistsAsync(incident.ResponsibleEmployeeId.Value))
        {
            throw new ValidationException($"Сотрудник с id={incident.ResponsibleEmployeeId} не найден");
        }

        incident.Title = incident.Title.Trim();
        incident.Description = string.IsNullOrWhiteSpace(incident.Description)
            ? null
            : incident.Description.Trim();
        incident.Severity = DomainValues.Check(incident.Severity, DomainValues.Criticalities, "severity");
        incident.Status = DomainValues.CheckOptional(incident.Status, DomainValues.IncidentStatuses, "status");
    }
}

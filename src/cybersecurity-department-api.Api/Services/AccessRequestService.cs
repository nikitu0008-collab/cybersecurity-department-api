using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Repositories;
using CybersecurityDepartment.Api.Validation;

namespace CybersecurityDepartment.Api.Services;

public class AccessRequestService
{
    private readonly AccessRequestRepository _requests;
    private readonly EmployeeRepository _employees;
    private readonly AssetRepository _assets;

    public AccessRequestService(
        AccessRequestRepository requests,
        EmployeeRepository employees,
        AssetRepository assets)
    {
        _requests = requests;
        _employees = employees;
        _assets = assets;
    }

    public async Task<List<AccessRequest>> GetAllAsync(
        string? status, long? employeeId, long? assetId, string? accessLevel)
    {
        status = DomainValues.CheckOptional(status, DomainValues.AccessRequestStatuses, "status");
        DomainValues.CheckId(employeeId, "employeeId");
        DomainValues.CheckId(assetId, "assetId");
        accessLevel = DomainValues.CheckOptional(accessLevel, DomainValues.AccessLevels, "accessLevel");
        return await _requests.GetAllAsync(status, employeeId, assetId, accessLevel);
    }

    public async Task<AccessRequest> GetByIdAsync(long id)
    {
        var request = await _requests.GetByIdAsync(id);
        if (request == null)
        {
            throw new NotFoundException($"Заявка на доступ с id={id} не найдена");
        }

        return request;
    }

    public async Task<AccessRequest> CreateAsync(AccessRequest request)
    {
        await PrepareAsync(request);
        return await _requests.CreateAsync(request);
    }

    public async Task<AccessRequest> UpdateAsync(long id, AccessRequest request)
    {
        await GetByIdAsync(id);
        await PrepareAsync(request);
        request.Id = id;

        var updated = await _requests.UpdateAsync(request);
        if (updated == null)
        {
            throw new NotFoundException($"Заявка на доступ с id={id} не найдена");
        }

        return updated;
    }

    public async Task<AccessRequest> ChangeStatusAsync(long id, StatusUpdateRequest update)
    {
        var request = await GetByIdAsync(id);
        var status = DomainValues.Check(update.Status, DomainValues.AccessRequestStatuses, "status");

        var allowed = request.Status switch
        {
            "pending" => status is "approved" or "rejected",
            "approved" => status == "revoked",
            _ => false
        };

        if (!allowed)
        {
            throw new ConflictException(
                $"Нельзя перевести заявку из статуса «{request.Status}» в «{status}»");
        }

        var updated = await _requests.ChangeStatusAsync(id, status);
        if (updated == null)
        {
            throw new NotFoundException($"Заявка на доступ с id={id} не найдена");
        }

        return updated;
    }

    public async Task DeleteAsync(long id)
    {
        var deleted = await _requests.DeleteAsync(id);
        if (!deleted)
        {
            throw new NotFoundException($"Заявка на доступ с id={id} не найдена");
        }
    }

    private async Task PrepareAsync(AccessRequest request)
    {
        if (!await _employees.ExistsAsync(request.EmployeeId))
        {
            throw new ValidationException($"Сотрудник с id={request.EmployeeId} не найден");
        }

        if (!await _assets.ExistsAsync(request.AssetId))
        {
            throw new ValidationException($"Актив с id={request.AssetId} не найден");
        }

        if (request.ApproverEmployeeId.HasValue &&
            !await _employees.ExistsAsync(request.ApproverEmployeeId.Value))
        {
            throw new ValidationException($"Сотрудник с id={request.ApproverEmployeeId} не найден");
        }

        request.AccessLevel = DomainValues.Check(request.AccessLevel, DomainValues.AccessLevels, "accessLevel");
        request.Status = DomainValues.CheckOptional(request.Status, DomainValues.AccessRequestStatuses, "status");
        request.Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
    }
}

using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Repositories;
using CybersecurityDepartment.Api.Validation;

namespace CybersecurityDepartment.Api.Services;

public class SecurityAuditService
{
    private readonly SecurityAuditRepository _audits;
    private readonly AssetRepository _assets;
    private readonly EmployeeRepository _employees;

    public SecurityAuditService(
        SecurityAuditRepository audits,
        AssetRepository assets,
        EmployeeRepository employees)
    {
        _audits = audits;
        _assets = assets;
        _employees = employees;
    }

    public async Task<List<SecurityAudit>> GetAllAsync(
        string? status, string? auditType, long? assetId, long? auditorId)
    {
        status = DomainValues.CheckOptional(status, DomainValues.AuditStatuses, "status");
        auditType = DomainValues.CheckOptional(auditType, DomainValues.AuditTypes, "auditType");
        DomainValues.CheckId(assetId, "assetId");
        DomainValues.CheckId(auditorId, "auditorId");
        return await _audits.GetAllAsync(status, auditType, assetId, auditorId);
    }

    public async Task<SecurityAudit> GetByIdAsync(long id)
    {
        var audit = await _audits.GetByIdAsync(id);
        if (audit == null)
        {
            throw new NotFoundException($"Проверка с id={id} не найдена");
        }

        return audit;
    }

    public async Task<SecurityAudit> CreateAsync(SecurityAudit audit)
    {
        await PrepareAsync(audit);
        return await _audits.CreateAsync(audit);
    }

    public async Task<SecurityAudit> UpdateAsync(long id, SecurityAudit audit)
    {
        await GetByIdAsync(id);
        await PrepareAsync(audit);
        audit.Id = id;

        var updated = await _audits.UpdateAsync(audit);
        if (updated == null)
        {
            throw new NotFoundException($"Проверка с id={id} не найдена");
        }

        return updated;
    }

    public async Task<SecurityAudit> ChangeStatusAsync(long id, StatusUpdateRequest request)
    {
        var audit = await GetByIdAsync(id);
        var status = DomainValues.Check(request.Status, DomainValues.AuditStatuses, "status");

        var allowed = audit.Status switch
        {
            "planned" => status is "in_progress" or "canceled",
            "in_progress" => status is "completed" or "canceled",
            _ => false
        };

        if (!allowed)
        {
            throw new ConflictException(
                $"Нельзя перевести проверку из статуса «{audit.Status}» в «{status}»");
        }

        string? result = null;
        if (status == "completed")
        {
            result = DomainValues.Check(request.Result, DomainValues.AuditResults, "result");
        }

        var updated = await _audits.ChangeStatusAsync(id, status, result);
        if (updated == null)
        {
            throw new NotFoundException($"Проверка с id={id} не найдена");
        }

        return updated;
    }

    public async Task DeleteAsync(long id)
    {
        var deleted = await _audits.DeleteAsync(id);
        if (!deleted)
        {
            throw new NotFoundException($"Проверка с id={id} не найдена");
        }
    }

    private async Task PrepareAsync(SecurityAudit audit)
    {
        if (!await _assets.ExistsAsync(audit.AssetId))
        {
            throw new ValidationException($"Актив с id={audit.AssetId} не найден");
        }

        if (audit.AuditorEmployeeId.HasValue &&
            !await _employees.ExistsAsync(audit.AuditorEmployeeId.Value))
        {
            throw new ValidationException($"Сотрудник с id={audit.AuditorEmployeeId} не найден");
        }

        if (!audit.PlannedDate.HasValue)
        {
            throw new ValidationException("Укажите плановую дату");
        }

        audit.Title = audit.Title.Trim();
        audit.AuditType = DomainValues.Check(audit.AuditType, DomainValues.AuditTypes, "auditType");
        audit.Status = DomainValues.CheckOptional(audit.Status, DomainValues.AuditStatuses, "status");
        audit.Result = DomainValues.CheckOptional(audit.Result, DomainValues.AuditResults, "result");
        audit.Description = string.IsNullOrWhiteSpace(audit.Description)
            ? null
            : audit.Description.Trim();
    }
}

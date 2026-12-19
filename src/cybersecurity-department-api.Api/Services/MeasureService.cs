using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Models;
using CybersecurityDepartment.Api.Repositories;
using CybersecurityDepartment.Api.Validation;

namespace CybersecurityDepartment.Api.Services;

public class MeasureService
{
    private readonly MeasureRepository _measures;
    private readonly VulnerabilityRepository _vulnerabilities;
    private readonly EmployeeRepository _employees;

    public MeasureService(
        MeasureRepository measures,
        VulnerabilityRepository vulnerabilities,
        EmployeeRepository employees)
    {
        _measures = measures;
        _vulnerabilities = vulnerabilities;
        _employees = employees;
    }

    public async Task<List<Measure>> GetAllAsync(
        string? status, string? priority, long? employeeId, long? vulnerabilityId)
    {
        status = DomainValues.CheckOptional(status, DomainValues.MeasureStatuses, "status");
        priority = DomainValues.CheckOptional(priority, DomainValues.MeasurePriorities, "priority");
        DomainValues.CheckId(employeeId, "employeeId");
        DomainValues.CheckId(vulnerabilityId, "vulnerabilityId");
        return await _measures.GetAllAsync(status, priority, employeeId, vulnerabilityId);
    }

    public async Task<Measure> GetByIdAsync(long id)
    {
        var measure = await _measures.GetByIdAsync(id);
        if (measure == null)
        {
            throw new NotFoundException($"Мероприятие с id={id} не найдено");
        }

        return measure;
    }

    public async Task<Measure> CreateAsync(Measure measure)
    {
        await PrepareAsync(measure);
        return await _measures.CreateAsync(measure);
    }

    public async Task<Measure> UpdateAsync(long id, Measure measure)
    {
        await GetByIdAsync(id);
        await PrepareAsync(measure);
        measure.Id = id;

        var updated = await _measures.UpdateAsync(measure);
        if (updated == null)
        {
            throw new NotFoundException($"Мероприятие с id={id} не найдено");
        }

        return updated;
    }

    public async Task<Measure> ChangeStatusAsync(long id, StatusUpdateRequest request)
    {
        await GetByIdAsync(id);
        var status = DomainValues.Check(request.Status, DomainValues.MeasureStatuses, "status");

        var updated = await _measures.ChangeStatusAsync(id, status);
        if (updated == null)
        {
            throw new NotFoundException($"Мероприятие с id={id} не найдено");
        }

        return updated;
    }

    public async Task DeleteAsync(long id)
    {
        var deleted = await _measures.DeleteAsync(id);
        if (!deleted)
        {
            throw new NotFoundException($"Мероприятие с id={id} не найдено");
        }
    }

    private async Task PrepareAsync(Measure measure)
    {
        if (!await _vulnerabilities.ExistsAsync(measure.VulnerabilityId))
        {
            throw new ValidationException($"Уязвимость с id={measure.VulnerabilityId} не найдена");
        }

        if (measure.AssigneeEmployeeId.HasValue &&
            !await _employees.ExistsAsync(measure.AssigneeEmployeeId.Value))
        {
            throw new ValidationException($"Сотрудник с id={measure.AssigneeEmployeeId} не найден");
        }

        if (!measure.DueDate.HasValue)
        {
            throw new ValidationException("Укажите срок выполнения");
        }

        measure.Title = measure.Title.Trim();
        measure.Description = string.IsNullOrWhiteSpace(measure.Description)
            ? null
            : measure.Description.Trim();
        measure.Priority = DomainValues.Check(measure.Priority, DomainValues.MeasurePriorities, "priority");
        measure.Status = DomainValues.CheckOptional(measure.Status, DomainValues.MeasureStatuses, "status");
    }
}

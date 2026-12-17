using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Repositories;

namespace CybersecurityDepartment.Api.Services;

public class ReportService
{
    private readonly ReportRepository _reports;

    public ReportService(ReportRepository reports)
    {
        _reports = reports;
    }

    public async Task<List<Dictionary<string, object?>>> GetOpenVulnerabilitiesAsync()
    {
        return await _reports.GetOpenVulnerabilitiesAsync();
    }

    public async Task<List<Dictionary<string, object?>>> GetIncidentsByStatusAsync(DateOnly? from, DateOnly? to)
    {
        CheckPeriod(from, to);
        return await _reports.GetIncidentsByStatusAsync(from, to);
    }

    public async Task<List<Dictionary<string, object?>>> GetOverdueMeasuresAsync()
    {
        return await _reports.GetOverdueMeasuresAsync();
    }

    public async Task<List<Dictionary<string, object?>>> GetCriticalAssetsAsync()
    {
        return await _reports.GetCriticalAssetsAsync();
    }

    public async Task<List<Dictionary<string, object?>>> GetEmployeeWorkloadAsync()
    {
        return await _reports.GetEmployeeWorkloadAsync();
    }

    public async Task<List<Dictionary<string, object?>>> GetActiveAccessesAsync()
    {
        return await _reports.GetActiveAccessesAsync();
    }

    public async Task<List<Dictionary<string, object?>>> GetAuditsByResultAsync(DateOnly? from, DateOnly? to)
    {
        CheckPeriod(from, to);
        return await _reports.GetAuditsByResultAsync(from, to);
    }

    private static void CheckPeriod(DateOnly? from, DateOnly? to)
    {
        if (from.HasValue && to.HasValue && from > to)
        {
            throw new ValidationException("Дата начала периода не может быть позже даты окончания");
        }
    }
}

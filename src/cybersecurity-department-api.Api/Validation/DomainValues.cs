using CybersecurityDepartment.Api.Exceptions;

namespace CybersecurityDepartment.Api.Validation;

public static class DomainValues
{
    public static readonly string[] AssetTypes =
    {
        "Сервер", "Рабочая станция", "Сетевое устройство", "Приложение", "База данных", "Другое"
    };

    public static readonly string[] Criticalities = { "low", "medium", "high", "critical" };
    public static readonly string[] Severities = { "low", "medium", "high", "critical" };
    public static readonly string[] VulnerabilityStatuses = { "open", "in_progress", "resolved", "accepted" };
    public static readonly string[] IncidentStatuses = { "new", "investigating", "contained", "resolved", "closed" };
    public static readonly string[] MeasurePriorities = { "low", "medium", "high" };
    public static readonly string[] MeasureStatuses = { "planned", "in_progress", "done" };
    public static readonly string[] AccessLevels = { "read", "write", "admin" };
    public static readonly string[] AccessRequestStatuses = { "pending", "approved", "rejected", "revoked" };
    public static readonly string[] AuditTypes = { "planned", "unscheduled", "external" };
    public static readonly string[] AuditStatuses = { "planned", "in_progress", "completed", "canceled" };
    public static readonly string[] AuditResults = { "passed", "violations_found" };
    public static readonly string[] UserRoles = { "admin", "manager" };

    public static string Check(string? value, string[] allowed, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value) || !allowed.Contains(value))
        {
            throw new ValidationException($"Недопустимое значение поля '{fieldName}'");
        }

        return value;
    }

    public static string? CheckOptional(string? value, string[] allowed, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Check(value, allowed, fieldName);
    }

    public static void CheckId(long? value, string fieldName)
    {
        if (value is <= 0)
        {
            throw new ValidationException($"Недопустимое значение поля '{fieldName}'");
        }
    }
}

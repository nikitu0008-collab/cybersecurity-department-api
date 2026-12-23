using CybersecurityDepartment.Api.Exceptions;

namespace CybersecurityDepartment.Api.Validation;

public static class StatusTransitions
{
    public static bool CanTransitionIncident(string from, string to) => (from, to) switch
    {
        ("new", "investigating") => true,
        ("investigating", "contained") => true,
        ("investigating", "resolved") => true,
        ("contained", "resolved") => true,
        ("resolved", "closed") => true,
        _ => false
    };

    public static bool CanTransitionMeasure(string from, string to) => (from, to) switch
    {
        ("planned", "in_progress") => true,
        ("in_progress", "done") => true,
        _ => false
    };

    public static bool CanTransitionAccessRequest(string from, string to) => (from, to) switch
    {
        ("pending", "approved") => true,
        ("pending", "rejected") => true,
        ("approved", "revoked") => true,
        _ => false
    };

    public static bool CanTransitionAudit(string from, string to) => (from, to) switch
    {
        ("planned", "in_progress") => true,
        ("planned", "canceled") => true,
        ("in_progress", "completed") => true,
        ("in_progress", "canceled") => true,
        _ => false
    };

    public static bool CanTransitionVulnerability(string from, string to) => (from, to) switch
    {
        ("open", "in_progress") => true,
        ("open", "resolved") => true,
        ("open", "accepted") => true,
        ("in_progress", "resolved") => true,
        ("in_progress", "accepted") => true,
        _ => false
    };

    public static void EnsureAllowed(bool allowed, string entity, string from, string to)
    {
        if (!allowed)
        {
            throw new ConflictException($"Недопустимый переход статуса {entity} из '{from}' в '{to}'");
        }
    }
}

using CybersecurityDepartment.Api.Validation;
using NUnit.Framework;

namespace CybersecurityDepartment.Api.Tests;

public class StatusTransitionsTests
{
    [TestCase("new", "investigating", true)]
    [TestCase("investigating", "resolved", true)]
    [TestCase("resolved", "closed", true)]
    [TestCase("new", "closed", false)]
    [TestCase("closed", "new", false)]
    public void Incident_Transitions(string from, string to, bool expected)
    {
        Assert.That(StatusTransitions.CanTransitionIncident(from, to), Is.EqualTo(expected));
    }

    [TestCase("planned", "in_progress", true)]
    [TestCase("in_progress", "done", true)]
    [TestCase("planned", "done", false)]
    public void Measure_Transitions(string from, string to, bool expected)
    {
        Assert.That(StatusTransitions.CanTransitionMeasure(from, to), Is.EqualTo(expected));
    }

    [TestCase("pending", "approved", true)]
    [TestCase("approved", "revoked", true)]
    [TestCase("rejected", "approved", false)]
    public void AccessRequest_Transitions(string from, string to, bool expected)
    {
        Assert.That(StatusTransitions.CanTransitionAccessRequest(from, to), Is.EqualTo(expected));
    }

    [TestCase("planned", "in_progress", true)]
    [TestCase("in_progress", "completed", true)]
    [TestCase("completed", "planned", false)]
    public void Audit_Transitions(string from, string to, bool expected)
    {
        Assert.That(StatusTransitions.CanTransitionAudit(from, to), Is.EqualTo(expected));
    }

    [TestCase("open", "resolved", true)]
    [TestCase("resolved", "open", false)]
    public void Vulnerability_Transitions(string from, string to, bool expected)
    {
        Assert.That(StatusTransitions.CanTransitionVulnerability(from, to), Is.EqualTo(expected));
    }
}

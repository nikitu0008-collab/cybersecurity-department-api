using CybersecurityDepartment.Api.Exceptions;
using CybersecurityDepartment.Api.Validation;
using NUnit.Framework;

namespace CybersecurityDepartment.Api.Tests;

public class DomainValuesTests
{
    [Test]
    public void Check_ValidValue_ReturnsValue()
    {
        var result = DomainValues.Check("admin", DomainValues.UserRoles, "role");
        Assert.That(result, Is.EqualTo("admin"));
    }

    [Test]
    public void Check_InvalidValue_ThrowsValidationException()
    {
        var ex = Assert.Throws<ValidationException>(() => DomainValues.Check("owner", DomainValues.UserRoles, "role"));
        Assert.That(ex!.Message, Does.Contain("role"));
    }

    [Test]
    public void CheckOptional_Empty_ReturnsNull()
    {
        var result = DomainValues.CheckOptional("", DomainValues.Criticalities, "criticality");
        Assert.That(result, Is.Null);
    }

    [Test]
    public void CheckId_NonPositive_Throws()
    {
        Assert.Throws<ValidationException>(() => DomainValues.CheckId(0, "assetId"));
    }
}

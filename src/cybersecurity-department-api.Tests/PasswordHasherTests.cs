using CybersecurityDepartment.Api.Services;
using NUnit.Framework;

namespace CybersecurityDepartment.Api.Tests;

public class PasswordHasherTests
{
    [Test]
    public void Hash_And_Verify_Success()
    {
        var hash = PasswordHasher.Hash("Secret123!");
        Assert.That(PasswordHasher.Verify("Secret123!", hash), Is.True);
    }

    [Test]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = PasswordHasher.Hash("Secret123!");
        Assert.That(PasswordHasher.Verify("wrong", hash), Is.False);
    }

    [Test]
    public void Verify_InvalidFormat_ReturnsFalse()
    {
        Assert.That(PasswordHasher.Verify("Secret123!", "bad-format"), Is.False);
    }
}

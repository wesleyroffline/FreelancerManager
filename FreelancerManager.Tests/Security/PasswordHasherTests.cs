using FluentAssertions;
using FreelancerManager.Infrastructure.Security;
using Xunit;

namespace FreelancerManager.Tests.Security;

public class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_Should_Not_Store_Plain_Text_Password()
    {
        var hash = _hasher.Hash("senha-segura");

        hash.Should().NotBe("senha-segura");
        hash.Should().NotContain("senha-segura");
        hash.Should().StartWith("pbkdf2-sha256$");
    }

    [Fact]
    public void Hash_Should_Use_Random_Salt()
    {
        _hasher.Hash("senha-segura").Should().NotBe(_hasher.Hash("senha-segura"));
    }

    [Fact]
    public void Verify_Should_Accept_Correct_Password_And_Reject_Wrong_One()
    {
        var hash = _hasher.Hash("senha-segura");

        _hasher.Verify("senha-segura", hash).Should().BeTrue();
        _hasher.Verify("senha-errada", hash).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("nao-e-um-hash")]
    [InlineData("pbkdf2-sha256$abc$!!$??")]
    public void Verify_Should_Return_False_For_Malformed_Hash(string malformedHash)
    {
        _hasher.Verify("senha-segura", malformedHash).Should().BeFalse();
    }
}

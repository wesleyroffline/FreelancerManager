using FluentAssertions;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;
using Xunit;

namespace FreelancerManager.Tests.Domain;

public class ClientTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Constructor_Should_Store_Digits_Only_For_Valid_Cpf()
    {
        var client = new Client(UserId, "Maria", "Maria@Exemplo.com", "529.982.247-25");

        client.Document.Should().Be("52998224725");
        client.Email.Should().Be("maria@exemplo.com");
    }

    [Fact]
    public void Constructor_Should_Store_Digits_Only_For_Valid_Cnpj()
    {
        var client = new Client(UserId, "Empresa XYZ", "contato@empresa.com", "11.222.333/0001-81");

        client.Document.Should().Be("11222333000181");
    }

    [Theory]
    [InlineData("111.111.111-11")] // todos os dígitos iguais
    [InlineData("529.982.247-26")] // dígito verificador errado
    [InlineData("11.222.333/0001-82")] // dígito verificador errado (CNPJ)
    [InlineData("123")] // curto demais
    [InlineData("")] // vazio
    public void Constructor_Should_Throw_DomainException_When_Document_Is_Invalid(string document)
    {
        Action act = () => new Client(UserId, "Maria", "maria@exemplo.com", document);

        act.Should().Throw<DomainException>()
            .WithMessage("*documento*");
    }

    [Theory]
    [InlineData("plainaddress")]
    [InlineData("missing-at-sign.com")]
    [InlineData("")]
    public void Constructor_Should_Throw_DomainException_When_Email_Is_Invalid(string email)
    {
        Action act = () => new Client(UserId, "Maria", email, "52998224725");

        act.Should().Throw<DomainException>()
            .WithMessage("*e-mail*");
    }
}

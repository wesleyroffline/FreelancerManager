using FluentAssertions;
using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Application.Interfaces.Security;
using FreelancerManager.Application.Services;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;
using Moq;
using Xunit;

namespace FreelancerManager.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<ITokenService> _tokenServiceMock = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _passwordHasherMock
            .Setup(x => x.Hash(It.IsAny<string>()))
            .Returns<string>(password => $"hash:{password}");
        _passwordHasherMock
            .Setup(x => x.Verify(It.IsAny<string>(), It.IsAny<string>()))
            .Returns<string, string>((password, hash) => hash == $"hash:{password}");
        _tokenServiceMock
            .Setup(x => x.GenerateToken(It.IsAny<User>()))
            .Returns(new GeneratedToken("token-de-teste", DateTime.UtcNow.AddHours(2)));

        _service = new AuthService(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _tokenServiceMock.Object);
    }

    [Fact]
    public async Task RegisterAsync_Should_Create_User_With_Hashed_Password_And_Return_Token()
    {
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync("ana@exemplo.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var result = await _service.RegisterAsync(
            new RegisterRequestDto("Ana", "Ana@Exemplo.com", "senha-segura"));

        result.Token.Should().Be("token-de-teste");
        result.Email.Should().Be("ana@exemplo.com");
        _userRepositoryMock.Verify(
            x => x.AddAsync(
                It.Is<User>(u => u.Email == "ana@exemplo.com" && u.PasswordHash == "hash:senha-segura"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_Should_Throw_Conflict_When_Email_Already_Exists()
    {
        var existing = new User("Ana", "ana@exemplo.com", "hash:senha-segura");
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync("ana@exemplo.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        Func<Task> act = () => _service.RegisterAsync(
            new RegisterRequestDto("Outra Ana", "ANA@exemplo.com", "outra-senha"));

        await act.Should().ThrowAsync<ConflictException>();
        _userRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_Should_Throw_When_Password_Is_Too_Short()
    {
        Func<Task> act = () => _service.RegisterAsync(
            new RegisterRequestDto("Ana", "ana@exemplo.com", "curta"));

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("*pelo menos 8*");
    }

    [Fact]
    public async Task LoginAsync_Should_Return_Token_When_Credentials_Are_Valid()
    {
        var user = new User("Ana", "ana@exemplo.com", "hash:senha-segura");
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync("ana@exemplo.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var result = await _service.LoginAsync(
            new LoginRequestDto("ANA@exemplo.com", "senha-segura"));

        result.Token.Should().Be("token-de-teste");
        result.UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task LoginAsync_Should_Throw_Same_Generic_Error_For_Wrong_Password_And_Unknown_Email()
    {
        var user = new User("Ana", "ana@exemplo.com", "hash:senha-segura");
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync("ana@exemplo.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _userRepositoryMock
            .Setup(x => x.GetByEmailAsync("ninguem@exemplo.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        Func<Task> wrongPassword = () => _service.LoginAsync(
            new LoginRequestDto("ana@exemplo.com", "senha-errada"));
        Func<Task> unknownEmail = () => _service.LoginAsync(
            new LoginRequestDto("ninguem@exemplo.com", "senha-errada"));

        await wrongPassword.Should().ThrowAsync<InvalidCredentialsException>()
            .WithMessage("E-mail ou senha inválidos.");
        await unknownEmail.Should().ThrowAsync<InvalidCredentialsException>()
            .WithMessage("E-mail ou senha inválidos.");
    }
}

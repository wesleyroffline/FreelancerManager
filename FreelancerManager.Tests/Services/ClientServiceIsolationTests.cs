using FluentAssertions;
using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Application.Services;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;
using Moq;
using Xunit;

namespace FreelancerManager.Tests.Services;

/// <summary>
/// Isolamento multiusuário na camada de serviço: o repositório é
/// sempre consultado com o userId do token, e dado de outro
/// freelancer se comporta como inexistente (404 na API).
/// </summary>
public class ClientServiceIsolationTests
{
    private readonly Mock<IClientRepository> _clientRepositoryMock = new();
    private readonly Mock<IContractRepository> _contractRepositoryMock = new();
    private readonly ClientService _service;
    private readonly Guid _ownerId = Guid.NewGuid();
    private readonly Guid _otherUserId = Guid.NewGuid();

    public ClientServiceIsolationTests()
    {
        _service = new ClientService(_clientRepositoryMock.Object, _contractRepositoryMock.Object);
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_Null_For_Client_Of_Another_User()
    {
        var client = new Client(_ownerId, "Maria", "maria@exemplo.com", "52998224725");
        _clientRepositoryMock
            .Setup(x => x.GetByIdAsync(_ownerId, client.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);
        _clientRepositoryMock
            .Setup(x => x.GetByIdAsync(_otherUserId, client.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        (await _service.GetByIdAsync(_ownerId, client.Id)).Should().NotBeNull();
        (await _service.GetByIdAsync(_otherUserId, client.Id)).Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_Should_Query_Repository_With_Current_User()
    {
        _clientRepositoryMock
            .Setup(x => x.GetAllAsync(_ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Client>
            {
                new(_ownerId, "Maria", "maria@exemplo.com", "52998224725")
            });
        _clientRepositoryMock
            .Setup(x => x.GetAllAsync(_otherUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Client>());

        (await _service.GetAllAsync(_ownerId)).Should().HaveCount(1);
        (await _service.GetAllAsync(_otherUserId)).Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_Should_Return_False_For_Client_Of_Another_User()
    {
        var clientId = Guid.NewGuid();
        _clientRepositoryMock
            .Setup(x => x.GetByIdAsync(_otherUserId, clientId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        var deleted = await _service.DeleteAsync(_otherUserId, clientId);

        deleted.Should().BeFalse();
        _clientRepositoryMock.Verify(
            x => x.DeleteAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateContract_For_Client_Of_Another_User_Should_Throw_NotFound()
    {
        var contractService = new ContractService(
            _contractRepositoryMock.Object, _clientRepositoryMock.Object);
        var otherUsersClientId = Guid.NewGuid();
        _clientRepositoryMock
            .Setup(x => x.GetByIdAsync(_otherUserId, otherUsersClientId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        Func<Task> act = () => contractService.CreateAsync(
            _otherUserId,
            new CreateContractRequestDto(otherUsersClientId, "Projeto", 1000m, DateTime.UtcNow));

        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Cliente não encontrado*");
    }
}

using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;

namespace FreelancerManager.Application.Services;

public sealed class ClientService(IClientRepository repository, IContractRepository contractRepository) : IClientService
{
    public async Task<ClientResponseDto> CreateAsync(Guid userId, CreateClientRequestDto request, CancellationToken cancellationToken = default)
    {
        var client = new Client(userId, request.Name, request.Email, request.Document);
        await repository.AddAsync(client, cancellationToken);

        return MapToDto(client);
    }

    public async Task<ClientResponseDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var client = await repository.GetByIdAsync(userId, id, cancellationToken);
        return client is null ? null : MapToDto(client);
    }

    public async Task<IReadOnlyList<ClientResponseDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var clients = await repository.GetAllAsync(userId, cancellationToken);
        return clients.Select(MapToDto).ToList();
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var client = await repository.GetByIdAsync(userId, id, cancellationToken);
        if (client is null) return false;

        // A regra de integridade vive no back-end: um cliente com contratos
        // ativos não pode ser excluído. O front-end não pode mais ser
        // burlado chamando a API diretamente.
        if (await contractRepository.HasActiveContractsAsync(userId, id, cancellationToken))
            throw new ConflictException("Cliente possui contratos ativos vinculados e não pode ser excluído.");

        await repository.DeleteAsync(client, cancellationToken);
        return true;
    }

    private static ClientResponseDto MapToDto(Client client)
        => new(client.Id, client.Name, client.Email, client.Document, client.CreatedAt);
}

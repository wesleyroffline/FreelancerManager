using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;

namespace FreelancerManager.Application.Services;

public sealed class ClientService(IClientRepository repository, IContractRepository contractRepository) : IClientService
{
    public async Task<ClientResponseDto> CreateAsync(CreateClientRequestDto request, CancellationToken cancellationToken = default)
    {
        var client = new Client(request.Name, request.Email, request.Document);
        await repository.AddAsync(client, cancellationToken);

        return MapToDto(client);
    }

    public async Task<ClientResponseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var client = await repository.GetByIdAsync(id, cancellationToken);
        return client is null ? null : MapToDto(client);
    }

    public async Task<IReadOnlyList<ClientResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var clients = await repository.GetAllAsync(cancellationToken);
        return clients.Select(MapToDto).ToList();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var client = await repository.GetByIdAsync(id, cancellationToken);
        if (client is null) return false;

        // A regra de integridade vive no back-end: um cliente com contratos
        // ativos não pode ser excluído. O front-end não pode mais ser
        // burlado chamando a API diretamente.
        if (await contractRepository.HasActiveContractsAsync(id, cancellationToken))
            throw new ConflictException("Cliente possui contratos ativos vinculados e não pode ser excluído.");

        await repository.DeleteAsync(client, cancellationToken);
        return true;
    }

    private static ClientResponseDto MapToDto(Client client)
        => new(client.Id, client.Name, client.Email, client.Document, client.CreatedAt);
}

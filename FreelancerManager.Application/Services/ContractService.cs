using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;

namespace FreelancerManager.Application.Services;

public sealed class ContractService(IContractRepository repository, IClientRepository clientRepository) : IContractService
{
    public async Task<ContractResponseDto> CreateAsync(Guid userId, CreateContractRequestDto request, CancellationToken cancellationToken = default)
    {
        // Cliente de outro freelancer também resulta em 404:
        // não vazamos a existência de dados alheios.
        var client = await clientRepository.GetByIdAsync(userId, request.ClientId, cancellationToken);
        if (client is null)
            throw new NotFoundException("Cliente não encontrado.");

        var contract = new Contract(request.ClientId, request.Title, request.TotalValue, request.StartDate);
        await repository.AddAsync(contract, cancellationToken);

        return MapToDto(contract);
    }

    public async Task<ContractResponseDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var contract = await repository.GetByIdAsync(userId, id, cancellationToken);
        return contract is null ? null : MapToDto(contract);
    }

    public async Task<IReadOnlyList<ContractResponseDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var contracts = await repository.GetAllAsync(userId, cancellationToken);
        return contracts.Select(MapToDto).ToList();
    }

    public async Task<ContractResponseDto> CompleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var contract = await repository.GetByIdAsync(userId, id, cancellationToken)
            ?? throw new NotFoundException("Contrato não encontrado.");

        contract.CompleteContract();
        await repository.UpdateAsync(contract, cancellationToken);
        return MapToDto(contract);
    }

    public async Task<ContractResponseDto> CancelAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var contract = await repository.GetByIdAsync(userId, id, cancellationToken)
            ?? throw new NotFoundException("Contrato não encontrado.");

        contract.CancelContract();
        await repository.UpdateAsync(contract, cancellationToken);
        return MapToDto(contract);
    }

    private static ContractResponseDto MapToDto(Contract contract)
    {
        return new ContractResponseDto(
            contract.Id,
            contract.ClientId,
            contract.Title,
            contract.TotalValue,
            contract.Status.ToString(),
            contract.StartDate);
    }
}

using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;

namespace FreelancerManager.Application.Services;

public sealed class ContractService(IContractRepository repository, IClientRepository clientRepository) : IContractService
{
    public async Task<ContractResponseDto> CreateAsync(CreateContractRequestDto request, CancellationToken cancellationToken = default)
    {
        var client = await clientRepository.GetByIdAsync(request.ClientId, cancellationToken);
        if (client is null)
            throw new NotFoundException("Cliente não encontrado.");

        var contract = new Contract(request.ClientId, request.Title, request.TotalValue, request.StartDate);
        await repository.AddAsync(contract, cancellationToken);

        return MapToDto(contract);
    }

    public async Task<ContractResponseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var contract = await repository.GetByIdAsync(id, cancellationToken);
        return contract is null ? null : MapToDto(contract);
    }

    public async Task<IReadOnlyList<ContractResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var contracts = await repository.GetAllAsync(cancellationToken);
        return contracts.Select(MapToDto).ToList();
    }

    public async Task<ContractResponseDto> CompleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var contract = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Contrato não encontrado.");

        contract.CompleteContract();
        await repository.UpdateAsync(contract, cancellationToken);
        return MapToDto(contract);
    }

    public async Task<ContractResponseDto> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var contract = await repository.GetByIdAsync(id, cancellationToken)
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

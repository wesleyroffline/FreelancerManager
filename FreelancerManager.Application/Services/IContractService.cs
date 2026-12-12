using FreelancerManager.Application.DTOs;

namespace FreelancerManager.Application.Services;

public interface IContractService
{
    Task<ContractResponseDto> CreateAsync(Guid userId, CreateContractRequestDto request, CancellationToken cancellationToken = default);
    Task<ContractResponseDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ContractResponseDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ContractResponseDto> CompleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<ContractResponseDto> CancelAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
}

using FreelancerManager.Application.DTOs;

namespace FreelancerManager.Application.Services;

public interface IClientService
{
    Task<ClientResponseDto> CreateAsync(Guid userId, CreateClientRequestDto request, CancellationToken cancellationToken = default);
    Task<ClientResponseDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClientResponseDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
}

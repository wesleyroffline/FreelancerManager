using FreelancerManager.Domain.Entities;

namespace FreelancerManager.Application.Interfaces.Repositories;

/// <summary>
/// Persistência de contratos filtrada pelo dono, via
/// <c>Contract.ClientId → Client.UserId</c>.
/// </summary>
public interface IContractRepository
{
    Task AddAsync(Contract contract, CancellationToken cancellationToken = default);
    Task<Contract?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Contract>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);
    Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default);
    Task<bool> HasActiveContractsAsync(Guid userId, Guid clientId, CancellationToken cancellationToken = default);
}

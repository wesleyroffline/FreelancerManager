using FreelancerManager.Domain.Entities;

namespace FreelancerManager.Application.Interfaces.Repositories;

/// <summary>
/// Contrato de persistência do agregado <see cref="Receipt"/>, sempre
/// filtrado pelo dono via <c>Receipt.ContractId → Contract.ClientId → Client.UserId</c>.
/// A implementação concreta fica em Infrastructure (Dependency Inversion).
/// </summary>
public interface IReceiptRepository
{
    Task AddAsync(Receipt receipt, CancellationToken cancellationToken = default);
    Task<Receipt?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Receipt>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);
    Task UpdateAsync(Receipt receipt, CancellationToken cancellationToken = default);
    Task DeleteAsync(Receipt receipt, CancellationToken cancellationToken = default);
}

using FreelancerManager.Domain.Entities;

namespace FreelancerManager.Application.Interfaces.Repositories;

/// <summary>
/// Persistência de clientes sempre filtrada pelo freelancer dono
/// (<c>userId</c> vindo do token). Cliente de outro usuário é
/// indistinguível de cliente inexistente.
/// </summary>
public interface IClientRepository
{
    Task AddAsync(Client client, CancellationToken cancellationToken = default);
    Task<Client?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Client>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeleteAsync(Client client, CancellationToken cancellationToken = default);
}

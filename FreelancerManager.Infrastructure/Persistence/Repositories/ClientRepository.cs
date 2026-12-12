using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreelancerManager.Infrastructure.Persistence.Repositories;

public sealed class ClientRepository(FreelancerManagerDbContext context) : IClientRepository
{
    public async Task AddAsync(Client client, CancellationToken cancellationToken = default)
    {
        await context.Clients.AddAsync(client, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Client?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        // Filtrado pelo dono: cliente de outro freelancer retorna null (404).
        return await context.Clients
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<Client>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Clients.AsNoTracking()
            .Where(c => c.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public async Task DeleteAsync(Client client, CancellationToken cancellationToken = default)
    {
        context.Clients.Remove(client);
        await context.SaveChangesAsync(cancellationToken);
    }
}

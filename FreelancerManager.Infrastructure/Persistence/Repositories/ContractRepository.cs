using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FreelancerManager.Infrastructure.Persistence.Repositories;

public sealed class ContractRepository(FreelancerManagerDbContext context) : IContractRepository
{
    public async Task AddAsync(Contract contract, CancellationToken cancellationToken = default)
    {
        await context.Contracts.AddAsync(contract, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Contract?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        // Dono do contrato = dono do cliente vinculado.
        return await OwnedContracts(userId)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Contract>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await OwnedContracts(userId).AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(Contract contract, CancellationToken cancellationToken = default)
    {
        context.Contracts.Update(contract);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> HasActiveContractsAsync(Guid userId, Guid clientId, CancellationToken cancellationToken = default)
    {
        return await OwnedContracts(userId).AsNoTracking()
            .AnyAsync(c => c.ClientId == clientId && c.Status == ContractStatus.Active, cancellationToken);
    }

    private IQueryable<Contract> OwnedContracts(Guid userId)
        => context.Contracts
            .Join(context.Clients,
                contract => contract.ClientId,
                client => client.Id,
                (contract, client) => new { contract, client })
            .Where(x => x.client.UserId == userId)
            .Select(x => x.contract);
}

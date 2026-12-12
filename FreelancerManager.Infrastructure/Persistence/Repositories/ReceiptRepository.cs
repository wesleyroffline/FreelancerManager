using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreelancerManager.Infrastructure.Persistence.Repositories;

public sealed class ReceiptRepository(FreelancerManagerDbContext context) : IReceiptRepository
{
    public async Task AddAsync(Receipt receipt, CancellationToken cancellationToken = default)
    {
        await context.Receipts.AddAsync(receipt, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Receipt?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        return await OwnedReceipts(userId)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Receipt>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await OwnedReceipts(userId).AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task UpdateAsync(Receipt receipt, CancellationToken cancellationToken = default)
    {
        context.Receipts.Update(receipt);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Receipt receipt, CancellationToken cancellationToken = default)
    {
        context.Receipts.Remove(receipt);
        await context.SaveChangesAsync(cancellationToken);
    }

    // Dono do recibo = dono do cliente do contrato vinculado.
    private IQueryable<Receipt> OwnedReceipts(Guid userId)
        => context.Receipts
            .Join(context.Contracts,
                receipt => receipt.ContractId,
                contract => contract.Id,
                (receipt, contract) => new { receipt, contract })
            .Join(context.Clients,
                x => x.contract.ClientId,
                client => client.Id,
                (x, client) => new { x.receipt, client })
            .Where(x => x.client.UserId == userId)
            .Select(x => x.receipt);
}

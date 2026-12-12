using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;

namespace FreelancerManager.Application.Services;

public sealed class ReceiptService(
    IReceiptRepository repository,
    ITaxCalculationStrategy taxStrategy,
    IContractRepository contractRepository) : IReceiptService
{
    public async Task<ReceiptResponseDto> CreateAsync(Guid userId, CreateReceiptRequestDto request, CancellationToken cancellationToken = default)
    {
        var contract = await contractRepository.GetByIdAsync(userId, request.ContractId, cancellationToken);
        if (contract is null)
            throw new NotFoundException("Contrato não encontrado.");

        var taxDeduction = taxStrategy.CalculateDeduction(request.GrossValue, request.CustomTaxPercentage);

        var receipt = new Receipt(
            request.ContractId,
            request.ReceiptNumber,
            request.GrossValue,
            taxDeduction,
            request.PaymentMethod,
            DateTime.UtcNow);

        await repository.AddAsync(receipt, cancellationToken);

        return MapToDto(receipt);
    }

    public async Task<ReceiptResponseDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var receipt = await repository.GetByIdAsync(userId, id, cancellationToken);
        return receipt is null ? null : MapToDto(receipt);
    }

    public async Task<IReadOnlyList<ReceiptResponseDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var receipts = await repository.GetAllAsync(userId, cancellationToken);
        return receipts.Select(MapToDto).ToList();
    }

    public async Task UpdateAsync(Guid userId, Guid id, UpdateReceiptRequestDto request, CancellationToken cancellationToken = default)
    {
        var receipt = await repository.GetByIdAsync(userId, id, cancellationToken)
            ?? throw new NotFoundException("Recibo não encontrado.");

        var taxDeduction = taxStrategy.CalculateDeduction(request.GrossValue, request.CustomTaxPercentage);

        receipt.Update(request.GrossValue, taxDeduction, request.PaymentMethod);

        await repository.UpdateAsync(receipt, cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var receipt = await repository.GetByIdAsync(userId, id, cancellationToken);
        if (receipt is null) return false;

        await repository.DeleteAsync(receipt, cancellationToken);
        return true;
    }

    private static ReceiptResponseDto MapToDto(Receipt receipt)
    {
        return new ReceiptResponseDto(
            receipt.Id,
            receipt.ContractId,
            receipt.ReceiptNumber,
            receipt.GrossValue,
            receipt.TaxDeductions,
            receipt.NetValue,
            receipt.PaymentMethod,
            receipt.IssuedAt);
    }
}

// --- CLASSE DA ESTRATÉGIA DE IMPOSTO ---
public sealed class StandardTaxCalculationStrategy : ITaxCalculationStrategy
{
    public decimal CalculateDeduction(decimal grossValue, decimal customTaxPercentage)
    {
        if (customTaxPercentage < 0 || customTaxPercentage > 100)
            throw new DomainException("A porcentagem de imposto deve estar entre 0 e 100.");

        if (customTaxPercentage == 0)
            return 0;

        var percentageAsDecimal = customTaxPercentage / 100m;
        return Math.Round(grossValue * percentageAsDecimal, 2, MidpointRounding.AwayFromZero);
    }
}

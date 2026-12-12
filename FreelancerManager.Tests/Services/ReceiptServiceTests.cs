using FluentAssertions;
using FreelancerManager.Application.DTOs;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Application.Services;
using FreelancerManager.Domain.Entities;
using FreelancerManager.Domain.Exceptions;
using Moq;
using Xunit;

namespace FreelancerManager.Tests.Services;

public class ReceiptServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IReceiptRepository> _repositoryMock;
    private readonly Mock<ITaxCalculationStrategy> _taxStrategyMock;
    private readonly Mock<IContractRepository> _contractRepositoryMock;
    private readonly ReceiptService _service;

    public ReceiptServiceTests()
    {
        // Configurando os "dublês" (Mocks)
        _repositoryMock = new Mock<IReceiptRepository>();
        _taxStrategyMock = new Mock<ITaxCalculationStrategy>();
        _contractRepositoryMock = new Mock<IContractRepository>();

        // Por padrão, o contrato referenciado existe.
        _contractRepositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Contract(Guid.NewGuid(), "Projeto Teste", 1000m, DateTime.UtcNow));

        // Instanciando o Service real, mas passando as dependências falsas
        _service = new ReceiptService(_repositoryMock.Object, _taxStrategyMock.Object, _contractRepositoryMock.Object);
    }

    [Fact]
    public async Task CreateAsync_Should_Calculate_Tax_Call_Repository_And_Return_Dto()
    {
        // Arrange (Preparação)
        var request = new CreateReceiptRequestDto(
            Guid.NewGuid(), "REC-123", 1000m, 10m, "PIX");

        // Simulando a resposta da Estratégia de Imposto (Fingindo que o imposto deu 100)
        _taxStrategyMock
            .Setup(x => x.CalculateDeduction(request.GrossValue, request.CustomTaxPercentage))
            .Returns(100m);

        // Act (Ação)
        var result = await _service.CreateAsync(UserId, request);

        // Assert (Verificação)

        // 1. O Service calculou e devolveu o DTO certo?
        result.Should().NotBeNull();
        result.GrossValue.Should().Be(1000m);
        result.TaxDeductions.Should().Be(100m);
        result.NetValue.Should().Be(900m);
        result.ReceiptNumber.Should().Be("REC-123");

        // 2. O Service mandou salvar no banco? (Verificando a chamada do Mock)
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<Receipt>(), It.IsAny<CancellationToken>()), Times.Once);

        // 3. O Service usou a estratégia de imposto? (Verificando a chamada do Mock)
        _taxStrategyMock.Verify(x => x.CalculateDeduction(1000m, 10m), Times.Once);

        // 4. O Service verificou se o contrato existe?
        _contractRepositoryMock.Verify(x => x.GetByIdAsync(UserId, request.ContractId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_Should_Throw_NotFoundException_When_Contract_Not_Found()
    {
        // Arrange
        _contractRepositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Contract?)null);

        var request = new CreateReceiptRequestDto(
            Guid.NewGuid(), "REC-404", 1000m, 10m, "PIX");

        // Act
        Func<Task> act = () => _service.CreateAsync(UserId, request);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage("*Contrato não encontrado*");
        _repositoryMock.Verify(x => x.AddAsync(It.IsAny<Receipt>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_Null_When_Receipt_Not_Found()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Simulando que o banco retornou null (recibo não existe)
        _repositoryMock
            .Setup(x => x.GetByIdAsync(UserId, id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Receipt?)null);

        // Act
        var result = await _service.GetByIdAsync(UserId, id);

        // Assert
        result.Should().BeNull();
    }
}

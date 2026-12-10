using FluentAssertions;
using FreelancerManager.Application.Services;
using FreelancerManager.Domain.Exceptions;
using Xunit;

namespace FreelancerManager.Tests.Services;

public class TaxCalculationTests
{
    private readonly StandardTaxCalculationStrategy _strategy = new();

    [Fact]
    public void CalculateDeduction_Should_Return_Percentage_Of_GrossValue()
    {
        _strategy.CalculateDeduction(1000m, 10m).Should().Be(100m);
    }

    [Fact]
    public void CalculateDeduction_Should_Return_Zero_When_Percentage_Is_Zero()
    {
        _strategy.CalculateDeduction(1000m, 0m).Should().Be(0m);
    }

    [Fact]
    public void CalculateDeduction_Should_Return_Full_GrossValue_When_Percentage_Is_100()
    {
        _strategy.CalculateDeduction(1000m, 100m).Should().Be(1000m);
    }

    [Fact]
    public void CalculateDeduction_Should_Round_To_Two_Decimals()
    {
        // 199,99 * 7,5% = 14,99925 -> 15,00 com arredondamento AwayFromZero.
        _strategy.CalculateDeduction(199.99m, 7.5m).Should().Be(15.00m);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100.01)]
    public void CalculateDeduction_Should_Throw_DomainException_When_Percentage_Is_Out_Of_Range(decimal percentage)
    {
        Action act = () => _strategy.CalculateDeduction(1000m, percentage);

        act.Should().Throw<DomainException>()
            .WithMessage("*0 e 100*");
    }
}

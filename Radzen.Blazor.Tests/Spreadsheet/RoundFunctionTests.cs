using Xunit;

using Radzen.Documents.Spreadsheet;
namespace Radzen.Blazor.Spreadsheet.Tests;

public class RoundFunctionTests
{
    readonly Worksheet sheet = new(10, 10);

    [Theory]
    [InlineData("=ROUND(1.005,2)", 1.01)]
    [InlineData("=ROUND(0-1.005,2)", -1.01)]
    [InlineData("=ROUNDUP(1.1,2)", 1.1)]
    [InlineData("=ROUNDUP(2.2,2)", 2.2)]
    [InlineData("=ROUNDUP(1.101,2)", 1.11)]
    [InlineData("=ROUNDDOWN(4.35,2)", 4.35)]
    [InlineData("=ROUNDDOWN(4.349,2)", 4.34)]
    [InlineData("=TRUNC(4.35,2)", 4.35)]
    [InlineData("=ROUNDDOWN(1234567890123456,0)", 1234567890123456d)]
    public void ShouldNotRoundOnBinaryNoise(string formula, double expected)
    {
        sheet.Cells["A1"].Formula = formula;

        Assert.Equal(expected, sheet.Cells["A1"].Value);
    }

    [Fact]
    public void ShouldRoundToOneDecimalPlace()
    {
        sheet.Cells["A1"].Formula = "=ROUND(2.15,1)";
        Assert.Equal(2.2, sheet.Cells["A1"].Value);

        sheet.Cells["A2"].Formula = "=ROUND(2.149,1)";
        Assert.Equal(2.1, sheet.Cells["A2"].Value);
    }

    [Fact]
    public void ShouldRoundNegativeWithAwayFromZeroMidpoint()
    {
        sheet.Cells["A1"].Formula = "=ROUND(0-1.475,2)";
        Assert.Equal(-1.48, sheet.Cells["A1"].Value);
    }

    [Fact]
    public void ShouldRoundWithNegativeDigits()
    {
        sheet.Cells["A1"].Formula = "=ROUND(21.5,0-1)";
        Assert.Equal(20d, sheet.Cells["A1"].Value);

        sheet.Cells["A2"].Formula = "=ROUND(626.3,0-3)";
        Assert.Equal(1000d, sheet.Cells["A2"].Value);

        sheet.Cells["A3"].Formula = "=ROUND(1.98,0-1)";
        Assert.Equal(0d, sheet.Cells["A3"].Value);

        sheet.Cells["A4"].Formula = "=ROUND(0-50.55,0-2)";
        Assert.Equal(-100d, sheet.Cells["A4"].Value);
    }
}
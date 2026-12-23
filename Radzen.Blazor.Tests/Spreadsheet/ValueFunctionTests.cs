using Xunit;

using Radzen.Documents.Spreadsheet;
namespace Radzen.Blazor.Spreadsheet.Tests;

public class ValueFunctionTests
{
    [Theory]
    [InlineData("50%", 0.5)]
    [InlineData("1e3", 1000d)]
    [InlineData("$1,000.50", 1000.5)]
    [InlineData("-$5", -5d)]
    [InlineData("(5)", -5d)]
    [InlineData("€5", 5d)]
    [InlineData("6:00 AM", 0.25)]
    [InlineData("1/1/2024", 45292d)]
    [InlineData("abc12", CellError.Value)]
    [InlineData("12 34", CellError.Value)]
    [InlineData("", CellError.Value)]
    public void Value_ParsesOnlyNumbersDatesAndTimes(string text, object expected)
    {
        var sheet = new Worksheet(10, 10);
        sheet.Cells["A1"].Formula = $"=VALUE(\"{text}\")";
        Assert.Equal(expected, sheet.Cells["A1"].Data.Value);
    }

    [Fact]
    public void Value_ParsesCurrency()
    {
        var sheet = new Worksheet(10, 10);
        sheet.Cells["A1"].Formula = "=VALUE(\"$1,000\")";
        Assert.Equal(1000d, sheet.Cells["A1"].Data.Value);
    }

    [Fact]
    public void Value_TimeDifferenceFractionOfDay()
    {
        var sheet = new Worksheet(10, 10);
        sheet.Cells["A1"].Formula = "=VALUE(\"16:48:00\")-VALUE(\"12:00:00\")";
        Assert.Equal(0.2d, (double)sheet.Cells["A1"].Data.Value!, precision: 10);
    }
}
using Xunit;

using Radzen.Documents.Spreadsheet;
namespace Radzen.Blazor.Spreadsheet.Tests;

public class WeeknumFunctionTests
{
    [Fact]
    public void Weeknum_Default_SundayStart()
    {
        var sheet = new Worksheet(10, 10);
        sheet.Cells["A1"].Data = CellData.FromDate(new System.DateTime(2012, 3, 9)); // Excel example
        sheet.Cells["B1"].Formula = "=WEEKNUM(A1)"; // default 1
        Assert.Equal(10, sheet.Cells["B1"].Data.GetValueOrDefault<double>());
    }

    [Fact]
    public void Weeknum_Type2_MondayStart()
    {
        var sheet = new Worksheet(10, 10);
        sheet.Cells["A1"].Data = CellData.FromDate(new System.DateTime(2012, 3, 9));
        sheet.Cells["B1"].Formula = "=WEEKNUM(A1, 2)"; // Monday start, System 1
        Assert.Equal(11, sheet.Cells["B1"].Data.GetValueOrDefault<double>());
    }

    [Fact]
    public void Weeknum_Type21_ISO()
    {
        var sheet = new Worksheet(10, 10);
        sheet.Cells["A1"].Data = CellData.FromDate(new System.DateTime(2012, 3, 9));
        sheet.Cells["B1"].Formula = "=WEEKNUM(A1, 21)"; // ISO
        Assert.Equal(10, sheet.Cells["B1"].Data.GetValueOrDefault<double>());
    }

    [Theory]
    [InlineData(2024, 12, 29, 52)]
    [InlineData(2024, 12, 30, 1)]
    [InlineData(2025, 12, 31, 1)]
    [InlineData(2026, 12, 31, 53)]
    [InlineData(2027, 1, 3, 53)]
    public void Weeknum_Type21_ISO_AroundNewYear(int year, int month, int day, double expected)
    {
        var sheet = new Worksheet(10, 10);
        sheet.Cells["A1"].Data = CellData.FromDate(new System.DateTime(year, month, day));
        sheet.Cells["B1"].Formula = "=WEEKNUM(A1, 21)";
        Assert.Equal(expected, sheet.Cells["B1"].Data.GetValueOrDefault<double>());
    }

    [Fact]
    public void Weeknum_InvalidReturnType_ReturnsNumError()
    {
        var sheet = new Worksheet(10, 10);
        sheet.Cells["A1"].Data = CellData.FromDate(new System.DateTime(2012, 3, 9));
        sheet.Cells["B1"].Formula = "=WEEKNUM(A1, 4)"; // invalid code
        Assert.Equal(CellError.Num, sheet.Cells["B1"].Data.GetValueOrDefault<CellError>());
    }
}
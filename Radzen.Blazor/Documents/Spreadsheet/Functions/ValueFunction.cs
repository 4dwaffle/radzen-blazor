#nullable enable

using System;
using System.Globalization;
using System.Linq;

namespace Radzen.Documents.Spreadsheet;

class ValueFunction : FormulaFunction
{
    public override string Name => "VALUE";

    public override FunctionParameter[] Parameters =>
    [
        new("text", ParameterType.Single, isRequired: true)
    ];

    public override CellData Evaluate(FunctionArguments arguments)
    {
        var arg = arguments.GetSingle("text");
        if (arg is null)
        {
            return CellData.FromError(CellError.Value);
        }

        if (arg.IsError)
        {
            return arg;
        }

        if (arg.Type == CellDataType.Number)
        {
            return arg;
        }

        if (arg.Type == CellDataType.Date)
        {
            var dt = arg.GetValueOrDefault<DateTime>();
            return CellData.FromNumber(dt.ToNumber());
        }

        // If boolean, Excel VALUE("TRUE") is #VALUE!; only text date/time/number formats allowed
        var s = arg.GetValueOrDefault<string?>() ?? string.Empty;

        if (TryParseNumber(s, out var num))
        {
            return CellData.FromNumber(num);
        }

        if (TimeSpan.TryParse(s, CultureInfo.InvariantCulture, out var ts))
        {
            // Excel stores times as fraction of a day. Round to 15 decimals to stabilize binary representation.
            var fraction = Math.Round(ts.TotalDays, 15, MidpointRounding.AwayFromZero);
            return CellData.FromNumber(fraction);
        }

        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault, out var dt2))
        {
            // Without a date the text is a time, which is a fraction of a day
            return CellData.FromNumber(dt2.Date == DateTime.MinValue ? dt2.TimeOfDay.TotalDays : dt2.ToNumber());
        }

        return CellData.FromError(CellError.Value);
    }

    private static bool TryParseNumber(string text, out double number)
    {
        text = string.Concat(text.Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.CurrencySymbol)).Trim();

        var isPercent = text.EndsWith('%', StringComparison.Ordinal);

        if (!double.TryParse(isPercent ? text[..^1] : text, NumberStyles.Number | NumberStyles.AllowParentheses | NumberStyles.AllowExponent,
            CultureInfo.InvariantCulture, out number))
        {
            return false;
        }

        if (isPercent)
        {
            number /= 100;
        }

        return true;
    }
}
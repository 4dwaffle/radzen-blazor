#nullable enable

using System;
using System.Globalization;

namespace Radzen.Documents.Spreadsheet;

class TextFunction : FormulaFunction
{
    public override string Name => "TEXT";

    public override FunctionParameter[] Parameters =>
    [
        new("value", ParameterType.Single, isRequired: true),
        new("format_text", ParameterType.Single, isRequired: true)
    ];

    public override CellData Evaluate(FunctionArguments arguments)
    {
        var valueArg = arguments.GetSingle("value");
        var formatArg = arguments.GetSingle("format_text");

        if (valueArg is null || formatArg is null)
        {
            return CellData.FromError(CellError.Value);
        }

        if (valueArg.IsError) 
        {
            return valueArg;
        }

        if (formatArg.IsError) 
        {
            return formatArg;
        }

        var format = formatArg.GetValueOrDefault<string?>();
        if (string.IsNullOrEmpty(format))
        {
            return CellData.FromError(CellError.Value);
        }

        if (NumberFormat.IsDateFormat(format))
        {
            var text = NumberFormat.Apply(format, GetDateTimeFromValue(valueArg), CellDataType.Date, CultureInfo.InvariantCulture);
            return CellData.FromString(text ?? string.Empty);
        }

        if (!TryCoerceToDouble(valueArg, out var number))
        {
            return CellData.FromError(CellError.Value);
        }

        // Scientific/percent/currency/zeros via .NET custom numeric format
        return CellData.FromString(number.ToString(format, CultureInfo.InvariantCulture));
    }

    private static bool TryCoerceToDouble(CellData valueArg, out double number)
    {
        if (valueArg.Type == CellDataType.Number)
        {
            number = valueArg.GetValueOrDefault<double>();
            return true;
        }
        if (valueArg.Type == CellDataType.Date)
        {
            // Excel stores dates as serials; use serial number for numeric formats
            number = valueArg.GetValueOrDefault<DateTime>().ToNumber();
            return true;
        }
        if (valueArg.TryCoerceToNumber(out var n, allowBooleans: false, nonNumericTextAsZero: false))
        {
            number = n;
            return true;
        }
        number = 0;
        return false;
    }

    private static DateTime GetDateTimeFromValue(CellData valueArg)
    {
        if (valueArg.Type == CellDataType.Date)
        {
            return valueArg.GetValueOrDefault<DateTime>();
        }
        if (valueArg.Type == CellDataType.Number)
        {
            var serial = valueArg.GetValueOrDefault<double>();
            return serial.ToDate();
        }
        if (valueArg.TryCoerceToNumber(out var n, allowBooleans: false, nonNumericTextAsZero: false))
        {
            return n.ToDate();
        }
        return new DateTime(1900, 1, 1);
    }
}

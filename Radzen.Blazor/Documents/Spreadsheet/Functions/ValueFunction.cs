#nullable enable

using System;
using System.Globalization;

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

        if (TryParseNumber(s, out var num) || TryParseTime(s, out num))
        {
            return CellData.FromNumber(num);
        }

        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.NoCurrentDateDefault, out var dt2))
        {
            if (dt2.Year > 1)
            {
                return CellData.FromNumber(dt2.ToNumber());
            }

            // Without a date the text is a time, which is a fraction of a day. A time with an offset would depend on the local time zone.
            if (dt2.Kind == DateTimeKind.Unspecified)
            {
                return CellData.FromNumber(dt2.TimeOfDay.TotalDays);
            }
        }

        return CellData.FromError(CellError.Value);
    }

    // Reads a number with an optional sign or parentheses, currency symbol and percent sign around it
    private static bool TryParseNumber(string text, out double number)
    {
        number = 0;

        var digits = text.AsSpan().Trim();
        var hasCurrency = false;
        var hasSign = false;
        var isNegative = false;
        var isOpen = false;

        while (digits.Length > 0 && !char.IsAsciiDigit(digits[0]) && digits[0] != '.')
        {
            var c = digits[0];

            if (IsCurrencySymbol(c) && !hasCurrency)
            {
                hasCurrency = true;
            }
            else if (c is '-' or '+' or '(' && !hasSign)
            {
                hasSign = true;
                isNegative = c != '+';
                isOpen = c == '(';
            }
            else
            {
                return false;
            }

            digits = digits[1..].TrimStart();
        }

        var isPercent = false;

        while (digits.Length > 0 && !char.IsAsciiDigit(digits[^1]) && digits[^1] != '.')
        {
            var c = digits[^1];

            if (IsCurrencySymbol(c) && !hasCurrency)
            {
                hasCurrency = true;
            }
            else if (c == '%' && !isPercent)
            {
                isPercent = true;
            }
            else if (c == ')' && isOpen)
            {
                isOpen = false;
            }
            else
            {
                return false;
            }

            digits = digits[..^1].TrimEnd();
        }

        if (isOpen || !HasValidGroups(digits) || !double.TryParse(digits, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands | NumberStyles.AllowExponent,
            CultureInfo.InvariantCulture, out number) || !double.IsFinite(number))
        {
            return false;
        }

        if (isPercent)
        {
            // Keep 15 significant digits as Excel does, because 12.3 / 100 is 0.12300000000000001
            number = double.Parse((number / 100).ToString("G15", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }

        if (isNegative)
        {
            number = -number;
        }

        return true;
    }

    // .NET ignores the position of group separators and reads 12,34 as 1234
    private static bool HasValidGroups(ReadOnlySpan<char> digits)
    {
        for (var i = 0; i < digits.Length; i++)
        {
            if (digits[i] == ',' && (i + 3 >= digits.Length || digits.Slice(i + 1, 3).ContainsAnyExceptInRange('0', '9')))
            {
                return false;
            }
        }

        return true;
    }

    // Reads h:mm and h:mm:ss. The hours can exceed a day.
    private static bool TryParseTime(string text, out double days)
    {
        days = 0;

        var parts = text.Trim().Split(':');
        var seconds = 0d;

        if (parts.Length is not (2 or 3) ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var hours) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) || minutes >= 60 ||
            parts.Length == 3 && (!double.TryParse(parts[2], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out seconds) || seconds >= 60))
        {
            return false;
        }

        days = (hours * 3600d + minutes * 60 + seconds) / 86400;

        return true;
    }

    private static bool IsCurrencySymbol(char c) => char.GetUnicodeCategory(c) == UnicodeCategory.CurrencySymbol;
}

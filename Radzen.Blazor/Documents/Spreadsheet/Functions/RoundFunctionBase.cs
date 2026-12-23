#nullable enable

using System;
using System.Globalization;

namespace Radzen.Documents.Spreadsheet;

abstract class RoundFunctionBase : FormulaFunction
{
    public override FunctionParameter[] Parameters =>
    [
        new("number", ParameterType.Single, isRequired: true),
        new("num_digits", ParameterType.Single, isRequired: true)
    ];

    protected abstract double Round(double value);

    protected virtual bool TryGetDefaultDigits(out int digits)
    {
        digits = 0;
        return false;
    }

    public override CellData Evaluate(FunctionArguments arguments)
    {
        var numberArg = arguments.GetSingle("number");
        var digitsArg = arguments.GetSingle("num_digits");

        if (numberArg is null)
        {
            return CellData.FromError(CellError.Value);
        }
        
        if (numberArg.IsError)
        {
            return numberArg;
        }

        if (digitsArg is not null && digitsArg.IsError)
        {
            return digitsArg;
        }

        if (!numberArg.TryCoerceToNumber(out var number, allowBooleans: false, nonNumericTextAsZero: false))
        {
            return CellData.FromError(CellError.Value);
        }

        double? digits = null;

        if (digitsArg is null)
        {
            if (TryGetDefaultDigits(out var def))
            {
                digits = def;
            }
            else
            {
                return CellData.FromError(CellError.Value);
            }
        }
        else if (digitsArg.TryCoerceToNumber(out var dn, allowBooleans: false, nonNumericTextAsZero: false))
        {
            digits = dn;
        }

        if (digits is null)
        {
            return CellData.FromError(CellError.Value);
        }

        var n = number;
        var d = (int)Math.Truncate(digits.Value);

        double result;

        if (d >= 0)
        {
            var factor = Math.Pow(10, d);
            var rounded = Round(RemoveBinaryNoise(Math.Abs(n) * factor));
            result = Math.Sign(n) * rounded / factor;
        }
        else
        {
            var factor = Math.Pow(10, -d);
            var rounded = Round(RemoveBinaryNoise(Math.Abs(n) / factor));
            result = Math.Sign(n) * rounded * factor;
        }

        return CellData.FromNumber(result);
    }

    // 1.1 * 100 is 110.00000000000001, which ROUNDUP would take to 111. Excel works with 15 significant
    // digits. From 1e15 on those no longer hold the whole integer part, so leave such values alone.
    private static double RemoveBinaryNoise(double value) => value < 1e15
        ? double.Parse(value.ToString("G15", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
        : value;
}
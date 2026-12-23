#nullable enable

using System;
using System.Globalization;

namespace Radzen.Documents.Spreadsheet;

static class SignificantDigits
{
    /// <summary>
    /// Rounds to the 15 significant digits Excel works with, so that 0.6 / 0.2 is 3 and not 2.9999999999999996.
    /// From 1e15 on those no longer hold the whole integer part, so such values stay as they are.
    /// </summary>
    public static double Round(double value) => Math.Abs(value) < 1e15
        ? double.Parse(value.ToString("G15", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
        : value;
}

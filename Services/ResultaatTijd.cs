using System.Globalization;
using System.Text.RegularExpressions;

namespace Zwemclub.Services;

public static partial class ResultaatTijd
{
    // Minuten zijn optioneel; seconden en honderdsten zijn verplicht, zoals op een zwemuitslag.
    public const string Patroon = @"^\s*(?:(\d{1,2}):([0-5]\d)|([0-5]?\d))[,.](\d{2})\s*$";

    public static bool TryNormaliseer(string invoer, out string tijd)
    {
        tijd = string.Empty;
        var match = TijdRegex().Match(invoer);
        if (!match.Success) return false;

        var minuten = match.Groups[1].Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : 0;
        var seconden = int.Parse(match.Groups[1].Success ? match.Groups[2].Value : match.Groups[3].Value, CultureInfo.InvariantCulture);
        var honderdsten = match.Groups[4].Value;
        if (minuten == 0 && seconden == 0 && honderdsten == "00") return false;

        tijd = minuten > 0 ? $"{minuten}:{seconden:00},{honderdsten}" : $"{seconden:00},{honderdsten}";
        return true;
    }

    [GeneratedRegex(Patroon)]
    private static partial Regex TijdRegex();
}

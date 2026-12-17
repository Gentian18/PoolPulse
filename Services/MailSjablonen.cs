using System.Text.RegularExpressions;

namespace Zwemclub.Services
{
    public record MailSjabloonDefinitie(int Id, string Omschrijving, IReadOnlyList<string> Velden, IReadOnlyList<string> VerplichteVelden);

    // De Id's verwijzen naar de rijen die in ZwemclubContext als seed worden toegevoegd.
    public static partial class MailSjablonen
    {
        public const int InschrijvingBevestigd = 1;
        public const int NieuweWedstrijd = 2;
        public const int InschrijvingGeannuleerd = 3;
        public const int WachtwoordReset = 4;
        public const int CarpoolAanvraag = 5;
        public const int CarpoolBevestigd = 6;

        public static readonly IReadOnlyList<MailSjabloonDefinitie> Alle =
        [
            new(InschrijvingBevestigd, "Wordt naar de zwemmer en gekoppelde ouders gestuurd bij definitieve bevestiging. De wedstrijdgegevens worden automatisch toegevoegd.",
                [], []),
            new(NieuweWedstrijd, "Wordt naar alle trainers gestuurd wanneer een nieuwe wedstrijd wordt toegevoegd.",
                ["Voornaam", "Wedstrijd", "Datum", "Locatie", "Deadline"], ["Wedstrijd", "Datum"]),
            new(InschrijvingGeannuleerd, "Wordt naar de zwemmer, de voogden en de trainers gestuurd wanneer een inschrijving wordt geannuleerd.",
                ["Zwemmer", "Wedstrijd", "Reeks", "Datum", "Startuur", "Reden"], ["Zwemmer", "Wedstrijd", "Reeks"]),
            new(WachtwoordReset, "Wordt gestuurd wanneer iemand een nieuw wachtwoord aanvraagt.",
                ["ResetLink"], ["ResetLink"]),
            new(CarpoolAanvraag, "Wordt naar de chauffeur gestuurd bij een nieuwe carpoolaanvraag.",
                ["Aanvrager", "Wedstrijd", "Vertrekplaats", "Vertrek", "AantalPersonen"], ["Aanvrager", "Wedstrijd", "AantalPersonen"]),
            new(CarpoolBevestigd, "Wordt naar de aanvrager gestuurd wanneer de chauffeur de aanvraag bevestigt.",
                ["Chauffeur", "Wedstrijd", "Vertrekplaats", "Vertrek", "AantalPersonen"], ["Chauffeur", "Wedstrijd", "AantalPersonen"])
        ];

        public static MailSjabloonDefinitie? Zoek(int id) => Alle.FirstOrDefault(definitie => definitie.Id == id);

        public static string Veld(string naam) => "{" + naam + "}";

        public static IReadOnlyList<string> GebruikteVelden(string tekst) =>
            VeldPatroon().Matches(tekst).Select(match => match.Groups[1].Value).Distinct().ToList();

        public static IReadOnlyList<string> OntbrekendeVelden(MailSjabloonDefinitie definitie, string onderwerp, string body)
        {
            var gebruikt = GebruikteVelden(onderwerp + "\n" + body);
            return definitie.VerplichteVelden.Where(veld => !gebruikt.Contains(veld)).ToList();
        }

        public static IReadOnlyList<string> OnbekendeVelden(MailSjabloonDefinitie definitie, string onderwerp, string body) =>
            GebruikteVelden(onderwerp + "\n" + body).Where(veld => !definitie.Velden.Contains(veld)).ToList();

        // Eén doorgang, zodat een ingevulde waarde die zelf "{...}" bevat niet opnieuw wordt vervangen.
        public static string VulIn(string tekst, IReadOnlyDictionary<string, string> waarden) =>
            VeldPatroon().Replace(tekst, match =>
                waarden.TryGetValue(match.Groups[1].Value, out var waarde) ? waarde : match.Value);

        [GeneratedRegex(@"\{(\w+)\}")]
        private static partial Regex VeldPatroon();
    }
}

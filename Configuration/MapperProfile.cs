using System.Linq.Expressions;
using Zwemclub.ViewModels;
using Zwemclub.ViewModels.Kinderen;

namespace Zwemclub.Configuration;

// Alleen de gegevens die hier expliciet worden genoemd, worden overgenomen.
public static class MapperProfile
{
    public static GebruikersbeheerRegelViewModel NaarGebruikersbeheerRegel(Gebruiker gebruiker, IList<string> rollen) => new()
    {
        Id = gebruiker.Id,
        Naam = $"{gebruiker.Voornaam} {gebruiker.Naam}".Trim(),
        Email = gebruiker.Email ?? string.Empty,
        IsActief = gebruiker.IsActief,
        Rollen = rollen.OrderBy(rol => rol).ToList()
    };

    public static GebruikersbeheerDetailsViewModel NaarGebruikersbeheerDetails(Gebruiker gebruiker, IList<string> rollen) => new()
    {
        Id = gebruiker.Id,
        Naam = $"{gebruiker.Voornaam} {gebruiker.Naam}".Trim(),
        Email = gebruiker.Email ?? string.Empty,
        Telefoonnummer = gebruiker.PhoneNumber,
        Geboortedatum = gebruiker.Geboortedatum,
        Geslacht = gebruiker.Geslacht?.Naam,
        UniekNummer = gebruiker.UniekNummer,
        FederatieNummer = gebruiker.FederatieNummer,
        IsActief = gebruiker.IsActief,
        ConcurrencyStamp = gebruiker.ConcurrencyStamp,
        GeselecteerdeRollen = rollen.ToList()
    };
    public static readonly Expression<Func<InschrijvingWedstrijd, InschrijvingBevestigenRegelViewModel>> InschrijvingTeBevestigen = inschrijving => new()
    {
        Id = inschrijving.Id,
        WedstrijdId = inschrijving.WedstrijdReeks.WedstrijdId,
        WedstrijdNaam = inschrijving.WedstrijdReeks.Wedstrijd.Naam,
        WedstrijdDatum = inschrijving.WedstrijdReeks.Wedstrijd.Datum,
        ZwemmerNaam = (inschrijving.Zwemmer.Voornaam ?? "") + " " + (inschrijving.Zwemmer.Naam ?? ""),
        ReeksNaam = inschrijving.WedstrijdReeks.ReeksType.Naam,
        Geslacht = inschrijving.WedstrijdReeks.Geslacht.Naam,
        Startuur = inschrijving.WedstrijdReeks.Startuur,
        IngeschrevenOp = inschrijving.DatumInschrijving
    };

    public static InschrijvingBevestigenViewModel NaarInschrijvingBevestigenOverzicht(
        List<InschrijvingBevestigenRegelViewModel> inschrijvingen, int? wedstrijdId)
    {
        var selectie = inschrijvingen.Any(i => i.WedstrijdId == wedstrijdId) ? wedstrijdId : null;
        return new InschrijvingBevestigenViewModel
        {
            WedstrijdId = selectie,
            Wedstrijden = inschrijvingen.GroupBy(i => new { i.WedstrijdId, i.WedstrijdNaam, i.WedstrijdDatum })
                .Select(groep => new InschrijvingBevestigenWedstrijdViewModel
                {
                    Id = groep.Key.WedstrijdId, Naam = groep.Key.WedstrijdNaam, Datum = groep.Key.WedstrijdDatum
                }).OrderBy(wedstrijd => wedstrijd.Datum).ThenBy(wedstrijd => wedstrijd.Naam).ToList(),
            Inschrijvingen = inschrijvingen.Where(i => !selectie.HasValue || i.WedstrijdId == selectie.Value).ToList()
        };
    }

    public static readonly Expression<Func<Wedstrijd, ResultaatKeuzeViewModel>> ResultaatWedstrijd = wedstrijd => new()
    {
        Id = wedstrijd.Id, Naam = wedstrijd.Naam, Datum = wedstrijd.Datum
    };

    public static readonly Expression<Func<WedstrijdReeks, ResultaatKeuzeViewModel>> ResultaatReeks = reeks => new()
    {
        Id = reeks.Id, Naam = reeks.ReeksType.Naam + " · " + reeks.Geslacht.Naam + " · " + reeks.Startuur
    };

    public static readonly Expression<Func<InschrijvingWedstrijd, ResultaatZwemmerViewModel>> ResultaatZwemmer = inschrijving => new()
    {
        InschrijvingId = inschrijving.Id,
        ZwemmerNaam = (inschrijving.Zwemmer.Voornaam ?? "") + " " + (inschrijving.Zwemmer.Naam ?? ""),
        Tijd = inschrijving.BehaaldeTijd,
        Plaats = inschrijving.BehaaldePlaats
    };

    public static readonly Expression<Func<Wedstrijd, InschrijvingWedstrijdKeuze>> InschrijvingWedstrijd = wedstrijd => new()
    {
        Id = wedstrijd.Id, Naam = wedstrijd.Naam, Datum = wedstrijd.Datum, Deadline = wedstrijd.DeadlineInschrijven
    };

    public static readonly Expression<Func<WedstrijdReeks, InschrijvingReeksKeuze>> InschrijvingReeks = reeks => new()
    {
        Id = reeks.Id, Naam = reeks.ReeksType.Naam, Geslacht = reeks.Geslacht.Naam,
        Startuur = reeks.Startuur, Capaciteit = reeks.MaxAantalInschrijvingen,
        ActieveInschrijvingen = reeks.Inschrijvingen.Count(i => !i.IsVerwijderd && i.DatumAnnulatie == null && i.Zwemmer.IsVerwijderd != true)
    };

    public static readonly Expression<Func<Gebruiker, InschrijvingZwemmerKeuze>> InschrijvingZwemmer = zwemmer => new()
    {
        Id = zwemmer.Id, Naam = (zwemmer.Voornaam ?? "") + " " + (zwemmer.Naam ?? "")
    };

    public static InschrijvingWedstrijd NaarNieuweInschrijving(string zwemmerId, int reeksId, DateTime datum) => new()
    {
        ZwemmerId = zwemmerId, WedstrijdReeksId = reeksId, DatumInschrijving = datum
    };

    public static readonly Expression<Func<WedstrijdReeks, WedstrijdReeksOverzichtViewModel>> ReeksBeheerOverzicht = reeks => new WedstrijdReeksOverzichtViewModel
    {
        Id = reeks.Id, Type = reeks.ReeksType.Naam, Geslacht = reeks.Geslacht.Naam,
        Startuur = reeks.Startuur, Capaciteit = reeks.MaxAantalInschrijvingen
    };

    public static WedstrijdReeksFormulierViewModel NaarReeksFormulier(WedstrijdReeks reeks) => new()
    {
        Id = reeks.Id, WedstrijdId = reeks.WedstrijdId, WedstrijdNaam = reeks.Wedstrijd.Naam,
        ReeksTypeId = reeks.ReeksTypeId, GeslachtId = reeks.GeslachtId,
        Startuur = reeks.Startuur, Capaciteit = reeks.MaxAantalInschrijvingen
    };

    public static void WerkWedstrijdReeksBij(WedstrijdReeksFormulierViewModel bron, WedstrijdReeks doel)
    {
        doel.ReeksTypeId = bron.ReeksTypeId!.Value;
        doel.GeslachtId = bron.GeslachtId!.Value;
        doel.Startuur = bron.Startuur;
        doel.MaxAantalInschrijvingen = bron.Capaciteit!.Value;
    }

    public static ContactViewModel NaarContact(Gebruiker bron) => new()
    {
        Voornaam = bron.Voornaam ?? string.Empty,
        Naam = bron.Naam ?? string.Empty,
        Email = bron.Email ?? string.Empty
    };

    public static MijnAccountViewModel NaarMijnAccount(Gebruiker bron) => new()
    {
        Voornaam = bron.Voornaam ?? string.Empty,
        Naam = bron.Naam ?? string.Empty,
        Geboortedatum = bron.Geboortedatum,
        GeslachtId = bron.GeslachtId,
        Emailadres = bron.Email ?? string.Empty,
        Telefoonnummer = bron.PhoneNumber ?? string.Empty
    };

    public static void WerkMijnAccountBij(MijnAccountViewModel bron, Gebruiker doel)
    {
        doel.Voornaam = bron.Voornaam;
        doel.Naam = bron.Naam;
        doel.Geboortedatum = bron.Geboortedatum;
        doel.GeslachtId = bron.GeslachtId;
        doel.Email = bron.Emailadres;
        doel.UserName = bron.Emailadres;
        doel.PhoneNumber = bron.Telefoonnummer;
    }

    public static Gebruiker NaarNieuweGebruiker(AccountAanmakenViewModel bron) => new()
    {
        Voornaam = bron.Voornaam, Naam = bron.Naam, Geboortedatum = bron.Geboortedatum,
        GeslachtId = bron.GeslachtId, Email = bron.Emailadres, UserName = bron.Emailadres,
        PhoneNumber = bron.Telefoonnummer
    };

    public static Gebruiker NaarNieuwKind(KindToevoegenViewModel bron) => new()
    {
        Voornaam = bron.Voornaam, Naam = bron.Naam,
        Geboortedatum = bron.Geboortedatum, GeslachtId = bron.GeslachtId
    };

    public static KindViewModel NaarKind(Gebruiker bron) => new()
    {
        Id = bron.Id, Voornaam = bron.Voornaam ?? string.Empty, Naam = bron.Naam ?? string.Empty,
        Geboortedatum = bron.Geboortedatum, UniekNummer = bron.UniekNummer, ProfielFoto = bron.ProfielFoto,
        Email = bron.Email, Telefoonnummer = bron.PhoneNumber
    };

    public static AccountBevestigingViewModel NaarAccountBevestiging(Gebruiker bron, string? geslacht, string rol) => new()
    {
        Voornaam = bron.Voornaam, Naam = bron.Naam, Geboortedatum = bron.Geboortedatum,
        Geslacht = geslacht, Emailadres = bron.Email, Telefoonnummer = bron.PhoneNumber, Rol = rol
    };

    public static KindWedstrijdViewModel NaarKindWedstrijd(InschrijvingWedstrijd inschrijving, WedstrijdReeks reeks, Wedstrijd wedstrijd, ReeksType reeksType, string status) => new()
    {
        WedstrijdNaam = wedstrijd.Naam, Datum = wedstrijd.Datum, ReeksNaam = reeksType.Naam,
        Startuur = reeks.Startuur, Status = status, BehaaldeTijd = inschrijving.BehaaldeTijd,
        BehaaldePlaats = inschrijving.BehaaldePlaats
    };

    public static readonly Expression<Func<InschrijvingWedstrijd, ZwemmerInschrijvingViewModel>> ZwemmerInschrijving = inschrijving => new ZwemmerInschrijvingViewModel
    {
        InschrijvingId = inschrijving.Id,
        WedstrijdId = inschrijving.WedstrijdReeks.WedstrijdId,
        WedstrijdNaam = inschrijving.WedstrijdReeks.Wedstrijd.Naam,
        Datum = inschrijving.WedstrijdReeks.Wedstrijd.Datum,
        Locatie = inschrijving.WedstrijdReeks.Wedstrijd.Plaats.Gemeente,
        ReeksNaam = inschrijving.WedstrijdReeks.ReeksType.Naam,
        Startuur = inschrijving.WedstrijdReeks.Startuur,
        Status = inschrijving.DatumAnnulatie != null ? "Geannuleerd" :
            inschrijving.DatumDefinitief != null ? "Bevestigd" : "Ingeschreven",
        BehaaldeTijd = inschrijving.BehaaldeTijd,
        BehaaldePlaats = inschrijving.BehaaldePlaats
    };

    public static AnnuleerInschrijvingViewModel NaarAnnuleerInschrijving(InschrijvingWedstrijd inschrijving) => new()
    {
        Id = inschrijving.Id,
        WedstrijdNaam = inschrijving.WedstrijdReeks.Wedstrijd.Naam,
        ReeksNaam = inschrijving.WedstrijdReeks.ReeksType.Naam,
        Datum = inschrijving.WedstrijdReeks.Wedstrijd.Datum,
        Startuur = inschrijving.WedstrijdReeks.Startuur
    };

    public static Carpool NaarCarpool(CarpoolToevoegenViewModel bron, string chauffeurId) => new()
    {
        // OuderId is de bestaande gebruikerssleutel en kan ook naar een zwemmer verwijzen.
        OuderId = chauffeurId,
        WedstrijdId = bron.WedstrijdId!.Value,
        VertrekPlaats = bron.VertrekPlaats.Trim(),
        VertrekUur = bron.VertrekUur!.Value,
        AantalBeschikbarePlaatsen = bron.AantalBeschikbarePlaatsen!.Value
    };

    public static Expression<Func<Carpool, CarpoolOverzichtViewModel>> CarpoolOverzicht(string gebruikerId) => carpool => new CarpoolOverzichtViewModel
    {
        Id = carpool.Id,
        ChauffeurId = carpool.OuderId,
        HeeftAanvraag = carpool.Deelnemers.Any(d => d.GebruikerId == gebruikerId),
        AanvraagBevestigd = carpool.Deelnemers.Any(d => d.GebruikerId == gebruikerId && d.IsBevestigd),
        WedstrijdNaam = carpool.Wedstrijd.Naam,
        WedstrijdDatum = carpool.Wedstrijd.Datum,
        Chauffeur = (carpool.Ouder.Voornaam ?? "") + " " + (carpool.Ouder.Naam ?? ""),
        VertrekPlaats = carpool.VertrekPlaats,
        VertrekUur = carpool.VertrekUur,
        AantalBeschikbarePlaatsen = carpool.AantalBeschikbarePlaatsen
    };

    public static GebruikerCarpool NaarCarpoolAanvraag(int carpoolId, string gebruikerId, int aantalPersonen) => new()
    {
        CarpoolId = carpoolId,
        GebruikerId = gebruikerId,
        AantalPersonen = aantalPersonen,
        DatumAanvraag = DateOnly.FromDateTime(DateTime.Today)
    };

    public static readonly Expression<Func<Carpool, CarpoolAanvragenViewModel>> CarpoolAanvragen = carpool => new CarpoolAanvragenViewModel
    {
        Id = carpool.Id,
        WedstrijdNaam = carpool.Wedstrijd.Naam,
        VertrekPlaats = carpool.VertrekPlaats,
        VertrekUur = carpool.VertrekUur,
        AantalBeschikbarePlaatsen = carpool.AantalBeschikbarePlaatsen,
        Aanvragen = carpool.Deelnemers.Where(d => d.Gebruiker.IsActief && d.Gebruiker.IsVerwijderd != true)
            .OrderBy(d => d.IsBevestigd).ThenBy(d => d.DatumAanvraag)
            .Select(d => new CarpoolAanvraagViewModel
            {
                Id = d.Id,
                Naam = (d.Gebruiker.Voornaam ?? "") + " " + (d.Gebruiker.Naam ?? ""),
                AantalPersonen = d.AantalPersonen,
                IsBevestigd = d.IsBevestigd,
                DatumAanvraag = d.DatumAanvraag
            }).ToList()
    };

    public static Plaats NaarPlaats(WedstrijdToevoegenViewModel bron) => new()
    {
        Naam = bron.PlaatsNaam, Straat = bron.Straat, HuisNummer = bron.HuisNummer,
        Postcode = bron.Postcode, Gemeente = bron.Gemeente, Land = bron.Land
    };

    public static Wedstrijd NaarWedstrijd(WedstrijdToevoegenViewModel bron, Plaats plaats) => new()
    {
        Naam = bron.Naam, Datum = bron.Datum!.Value, DeadlineInschrijven = bron.DeadlineInschrijven!.Value,
        UrlWedstrijd = bron.UrlWedstrijd, Plaats = plaats
    };

    public static WedstrijdOverzichtViewModel NaarBeheerOverzicht(Wedstrijd bron, IReadOnlyDictionary<int, Plaats> plaatsen) => new()
    {
        Id = bron.Id, Naam = bron.Naam, Datum = bron.Datum,
        Locatie = plaatsen.TryGetValue(bron.PlaatsId, out var plaats) ? plaats.Gemeente : "Locatie niet gevonden"
    };

    // Expressions blijven onderdeel van de SQL-query, inclusief filters en sortering.
    public static readonly Expression<Func<Wedstrijd, WedstrijdOverzichtViewModel>> PubliekOverzicht = wedstrijd => new WedstrijdOverzichtViewModel
    {
        Id = wedstrijd.Id, Naam = wedstrijd.Naam, Datum = wedstrijd.Datum, Locatie = wedstrijd.Plaats.Gemeente
    };

    public static readonly Expression<Func<Wedstrijd, WedstrijdDetailsViewModel>> PubliekeDetails = wedstrijd => new WedstrijdDetailsViewModel
    {
        Id = wedstrijd.Id,
        Naam = wedstrijd.Naam,
        Datum = wedstrijd.Datum,
        Locatie = wedstrijd.Plaats.Naam,
        Adres = wedstrijd.Plaats.Straat + " " + wedstrijd.Plaats.HuisNummer + ", " + wedstrijd.Plaats.Postcode + " " + wedstrijd.Plaats.Gemeente,
        Reeksen = wedstrijd.Reeksen.Where(reeks => !reeks.IsVerwijderd)
            .OrderBy(reeks => reeks.Startuur).ThenBy(reeks => reeks.Id)
            .Select(reeks => new ReeksViewModel
            {
                Naam = reeks.ReeksType.Naam, Geslacht = reeks.Geslacht.Naam, Startuur = reeks.Startuur,
                Deelnemers = reeks.Inschrijvingen
                    .Where(inschrijving => inschrijving.DatumDefinitief != null && inschrijving.DatumAnnulatie == null && !inschrijving.IsVerwijderd && inschrijving.Zwemmer.IsVerwijderd != true && inschrijving.Zwemmer.IsActief)
                    .OrderBy(inschrijving => inschrijving.Zwemmer.Naam).ThenBy(inschrijving => inschrijving.Zwemmer.Voornaam)
                    .Select(inschrijving => new DeelnemerViewModel
                    {
                        Voornaam = inschrijving.Zwemmer.Voornaam, Naam = inschrijving.Zwemmer.Naam,
                        BehaaldeTijd = inschrijving.BehaaldeTijd, BehaaldePlaats = inschrijving.BehaaldePlaats
                    }).ToList()
            }).ToList()
    };

    public static EmailSjabloonOverzichtViewModel NaarEmailSjabloonOverzicht(Mail mail, MailSjabloonDefinitie definitie) => new()
    {
        Id = mail.Id, Naam = mail.Naam, Omschrijving = definitie.Omschrijving, Onderwerp = mail.Onderwerp,
        OntbrekendeVelden = MailSjablonen.OntbrekendeVelden(definitie, mail.Onderwerp, mail.Body)
    };

    public static EmailSjabloonFormulierViewModel NaarEmailSjabloonFormulier(Mail mail, MailSjabloonDefinitie definitie) => new EmailSjabloonFormulierViewModel
    {
        Id = mail.Id, Onderwerp = mail.Onderwerp, Body = mail.Body
    }.MetDefinitie(mail, definitie);

    public static EmailSjabloonFormulierViewModel MetDefinitie(this EmailSjabloonFormulierViewModel formulier, Mail mail, MailSjabloonDefinitie definitie)
    {
        formulier.Naam = mail.Naam;
        formulier.Omschrijving = definitie.Omschrijving;
        formulier.Velden = definitie.Velden;
        formulier.VerplichteVelden = definitie.VerplichteVelden;
        return formulier;
    }

    public static void WerkEmailSjabloonBij(EmailSjabloonFormulierViewModel bron, Mail doel)
    {
        doel.Onderwerp = bron.Onderwerp.Trim();
        doel.Body = bron.Body.Trim();
    }

    public static ZwemmerOverzichtViewModel NaarZwemmerOverzicht(Gebruiker bron, bool zitInMijnGroep) => new()
    {
        Id = bron.Id,
        Voornaam = bron.Voornaam,
        Naam = bron.Naam,
        Geboortedatum = bron.Geboortedatum,
        IsActief = bron.IsActief,
        ZitInMijnGroep = zitInMijnGroep
    };

    public static ZwemmerDetailsViewModel NaarZwemmerDetails(Gebruiker bron, bool zitInMijnGroep) => new()
    {
        Id = bron.Id,
        Voornaam = bron.Voornaam,
        Naam = bron.Naam,
        Geboortedatum = bron.Geboortedatum,
        FederatieNummer = bron.FederatieNummer,
        ProfielFoto = bron.ProfielFoto,
        IsActief = bron.IsActief,
        ZitInMijnGroep = zitInMijnGroep
    };

    public static TrainerHistoriekViewModel NaarTrainerHistoriek(TrainerGroep koppeling, Gebruiker? trainer, bool isHuidigeKoppeling) => new()
    {
        TrainerId = koppeling.TrainerId,
        Voornaam = trainer?.Voornaam,
        Naam = trainer?.Naam,
        DatumVanaf = koppeling.DatumVanaf,
        DatumTot = koppeling.DatumTot,
        IsHuidigeKoppeling = isHuidigeKoppeling
    };
}

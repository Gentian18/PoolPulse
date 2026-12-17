using Zwemclub.Services.Interface;

namespace Zwemclub.Services;

public class CarpoolMailService(
    ZwemclubContext context,
    IEmailService emailService,
    IMailSjabloonService sjabloonService,
    ILogger<CarpoolMailService> logger) : ICarpoolMailService
{
    public Task<bool> VerstuurAanvraagAsync(int aanvraagId) => VerstuurAsync(aanvraagId, false);

    public Task<bool> VerstuurBevestigingAsync(int aanvraagId) => VerstuurAsync(aanvraagId, true);

    private async Task<bool> VerstuurAsync(int aanvraagId, bool bevestigd)
    {
        try
        {
            var aanvraag = await context.GebruikerCarpools.AsNoTracking()
                .Include(a => a.Gebruiker)
                .Include(a => a.Carpool).ThenInclude(c => c.Ouder)
                .Include(a => a.Carpool).ThenInclude(c => c.Wedstrijd)
                .SingleOrDefaultAsync(a => a.Id == aanvraagId);
            if (aanvraag == null) return false;

            var ontvanger = bevestigd ? aanvraag.Gebruiker : aanvraag.Carpool.Ouder;
            if (string.IsNullOrWhiteSpace(ontvanger.Email)) return false;

            var waarden = new Dictionary<string, string>
            {
                ["Aanvrager"] = $"{aanvraag.Gebruiker.Voornaam} {aanvraag.Gebruiker.Naam}".Trim(),
                ["Chauffeur"] = $"{aanvraag.Carpool.Ouder.Voornaam} {aanvraag.Carpool.Ouder.Naam}".Trim(),
                ["Wedstrijd"] = aanvraag.Carpool.Wedstrijd.Naam,
                ["Vertrekplaats"] = aanvraag.Carpool.VertrekPlaats,
                ["Vertrek"] = aanvraag.Carpool.VertrekUur.ToString("dd/MM/yyyy HH:mm"),
                ["AantalPersonen"] = aanvraag.AantalPersonen.ToString()
            };
            var (onderwerp, bericht) = await sjabloonService.MaakMailAsync(
                bevestigd ? MailSjablonen.CarpoolBevestigd : MailSjablonen.CarpoolAanvraag, waarden);
            await emailService.VerstuurAsync(ontvanger.Email.Trim(), onderwerp, bericht);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "De carpoolmail voor aanvraag {AanvraagId} kon niet worden verstuurd.", aanvraagId);
            return false;
        }
    }
}

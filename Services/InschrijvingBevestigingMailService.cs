using Zwemclub.Services.Interface;

namespace Zwemclub.Services;

public class InschrijvingBevestigingMailService(
    ZwemclubContext context,
    IEmailService emailService,
    IMailSjabloonService sjabloonService,
    ILogger<InschrijvingBevestigingMailService> logger) : IInschrijvingBevestigingMailService
{
    public async Task<bool> VerstuurAsync(int inschrijvingId)
    {
        try
        {
            var inschrijving = await context.InschrijvingWedstrijden.AsNoTracking()
                .Include(i => i.Zwemmer)
                .Include(i => i.WedstrijdReeks).ThenInclude(r => r.Wedstrijd)
                .Include(i => i.WedstrijdReeks).ThenInclude(r => r.ReeksType)
                .Include(i => i.WedstrijdReeks).ThenInclude(r => r.Geslacht)
                .SingleOrDefaultAsync(i => i.Id == inschrijvingId);
            if (inschrijving == null) return false;

            var ouders = await context.VoogdZwemmers.AsNoTracking()
                .Where(koppeling => koppeling.ZwemmerId == inschrijving.ZwemmerId &&
                    koppeling.Voogd.IsActief && koppeling.Voogd.IsVerwijderd != true &&
                    context.UserRoles.Any(gebruikersRol => gebruikersRol.UserId == koppeling.VoogdId &&
                        context.Roles.Any(rol => rol.Id == gebruikersRol.RoleId && rol.NormalizedName == "OUDER")))
                .Select(koppeling => koppeling.Voogd.Email).ToListAsync();
            var adressen = ouders.Prepend(inschrijving.Zwemmer.Email).ToList();
            var allesGelukt = adressen.All(email => !string.IsNullOrWhiteSpace(email));
            var ontvangers = adressen.Where(email => !string.IsNullOrWhiteSpace(email))
                .Select(email => email!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase);

            var (onderwerp, bericht) = await sjabloonService.MaakMailAsync(
                MailSjablonen.InschrijvingBevestigd, new Dictionary<string, string>());
            var reeks = inschrijving.WedstrijdReeks;
            bericht += $"\n\nZwemmer: {inschrijving.Zwemmer.Voornaam} {inschrijving.Zwemmer.Naam}" +
                $"\nWedstrijd: {reeks.Wedstrijd.Naam}\nDatum: {reeks.Wedstrijd.Datum:dd/MM/yyyy}" +
                $"\nReeks: {reeks.ReeksType.Naam} ({reeks.Geslacht.Naam})\nStartuur: {reeks.Startuur}";

            foreach (var ontvanger in ontvangers)
            {
                try { await emailService.VerstuurAsync(ontvanger, onderwerp, bericht); }
                catch (Exception ex)
                {
                    allesGelukt = false;
                    logger.LogWarning(ex, "Een bevestigingsmail voor inschrijving {InschrijvingId} kon niet worden verstuurd.", inschrijvingId);
                }
            }
            return allesGelukt;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "De bevestigingsmails voor inschrijving {InschrijvingId} konden niet worden voorbereid.", inschrijvingId);
            return false;
        }
    }
}

using System.Data;
using System.Data.Common;
using Zwemclub.Configuration;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Ouder,Zwemmer,Voorzitter")]
public class CarpoolAanvragenController(
    ZwemclubContext context,
    UserManager<Gebruiker> userManager,
    ICarpoolMailService mailService,
    ILogger<CarpoolAanvragenController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var gebruikerId = userManager.GetUserId(User);
        if (gebruikerId == null) return Unauthorized();

        var carpool = await context.Carpools.AsNoTracking()
            .Where(c => c.Id == id && c.OuderId == gebruikerId && c.IsVerwijderd != true &&
                !c.Wedstrijd.IsVerwijderd && c.VertrekUur > DateTime.Now)
            .Select(MapperProfile.CarpoolAanvragen).SingleOrDefaultAsync();
        return carpool == null ? NotFound() : View(carpool);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aanvragen(int id, int? aantalPersonen)
    {
        var gebruikerId = userManager.GetUserId(User);
        if (gebruikerId == null) return Unauthorized();
        if (aantalPersonen is null or < 1)
        {
            ZetMelding("Kies minstens één plaats.", true);
            return RedirectToAction("Index", "Carpools");
        }

        int aanvraagId;
        int wedstrijdId;
        try
        {
            // De plaatsen worden pas bij bevestiging gereserveerd. De controle bij aanvraag
            // blijft wel beschermd tegen gelijktijdige wijzigingen aan de rit.
            await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var carpool = await context.Carpools.SingleOrDefaultAsync(c => c.Id == id &&
                c.IsVerwijderd != true && !c.Wedstrijd.IsVerwijderd &&
                c.Ouder.IsActief && c.Ouder.IsVerwijderd != true && c.VertrekUur > DateTime.Now);
            if (carpool == null || carpool.OuderId == gebruikerId ||
                carpool.AantalBeschikbarePlaatsen < aantalPersonen ||
                await context.GebruikerCarpools.AnyAsync(a => a.CarpoolId == id && a.GebruikerId == gebruikerId))
            {
                ZetMelding("Je aanvraag kon niet worden geplaatst. De rit of het aantal plaatsen is niet meer beschikbaar, of je hebt al een aanvraag.", true);
                return RedirectToAction("Index", "Carpools");
            }

            var aanvraag = MapperProfile.NaarCarpoolAanvraag(id, gebruikerId, aantalPersonen.Value);
            context.GebruikerCarpools.Add(aanvraag);
            await context.SaveChangesAsync();
            await transactie.CommitAsync();
            aanvraagId = aanvraag.Id;
            wedstrijdId = carpool.WedstrijdId;
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Aanvraag voor carpool {CarpoolId} is mislukt.", id);
            ZetMelding("De aanvraag kon niet worden opgeslagen. Probeer opnieuw.", true);
            return RedirectToAction("Index", "Carpools");
        }

        var mailGelukt = await mailService.VerstuurAanvraagAsync(aanvraagId);
        ZetMelding(mailGelukt
            ? "Je aanvraag is verstuurd. De chauffeur ontvangt een e-mail."
            : "Je aanvraag is opgeslagen, maar de e-mail naar de chauffeur kon niet worden verstuurd.", !mailGelukt);
        return RedirectToAction("Index", "Carpools", new { wedstrijdId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Bevestigen(int id, int carpoolId)
    {
        var gebruikerId = userManager.GetUserId(User);
        if (gebruikerId == null) return Unauthorized();

        try
        {
            await using var transactie = await context.Database.BeginTransactionAsync();
            var nu = DateTime.Now;
            var aanvraag = await context.GebruikerCarpools.AsNoTracking().SingleOrDefaultAsync(a =>
                a.Id == id && a.CarpoolId == carpoolId && a.Carpool.OuderId == gebruikerId &&
                a.Carpool.IsVerwijderd != true && !a.Carpool.Wedstrijd.IsVerwijderd &&
                a.Carpool.VertrekUur > nu && a.Gebruiker.IsActief && a.Gebruiker.IsVerwijderd != true &&
                !a.IsBevestigd && a.AantalPersonen > 0);
            if (aanvraag == null)
            {
                ZetMelding("Deze aanvraag kan niet meer worden bevestigd.", true);
                return RedirectToAction(nameof(Index), new { id = carpoolId });
            }

            // Voorwaardelijke updates voorkomen dubbele bevestiging en te veel bezette plaatsen.
            var bevestigd = await context.GebruikerCarpools.Where(a => a.Id == id && !a.IsBevestigd)
                .ExecuteUpdateAsync(w => w.SetProperty(a => a.IsBevestigd, true)
                    .SetProperty(a => a.DatumBevestigd, DateOnly.FromDateTime(nu)));
            var plaatsenGewijzigd = bevestigd == 1
                ? await context.Carpools.Where(c => c.Id == carpoolId && c.OuderId == gebruikerId &&
                    c.IsVerwijderd != true && !c.Wedstrijd.IsVerwijderd && c.VertrekUur > nu &&
                    c.AantalBeschikbarePlaatsen >= aanvraag.AantalPersonen)
                    .ExecuteUpdateAsync(w => w.SetProperty(c => c.AantalBeschikbarePlaatsen,
                        c => c.AantalBeschikbarePlaatsen - aanvraag.AantalPersonen))
                : 0;
            if (plaatsenGewijzigd != 1)
            {
                await transactie.RollbackAsync();
                ZetMelding("De aanvraag is al verwerkt of er zijn niet genoeg vrije plaatsen meer.", true);
                return RedirectToAction(nameof(Index), new { id = carpoolId });
            }
            await transactie.CommitAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Bevestigen van carpoolaanvraag {AanvraagId} is mislukt.", id);
            ZetMelding("De aanvraag kon niet worden bevestigd. Probeer opnieuw.", true);
            return RedirectToAction(nameof(Index), new { id = carpoolId });
        }

        var mailGelukt = await mailService.VerstuurBevestigingAsync(id);
        ZetMelding(mailGelukt
            ? "De aanvraag is bevestigd. De deelnemer ontvangt een e-mail."
            : "De aanvraag is bevestigd, maar de bevestigingsmail kon niet worden verstuurd.", !mailGelukt);
        return RedirectToAction(nameof(Index), new { id = carpoolId });
    }

    private void ZetMelding(string melding, bool waarschuwing)
    {
        TempData["CarpoolMelding"] = melding;
        TempData["CarpoolWaarschuwing"] = waarschuwing;
    }
}

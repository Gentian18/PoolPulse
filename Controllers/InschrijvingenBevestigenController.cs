using System.Data.Common;
using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Trainer,Voorzitter")]
public class InschrijvingenBevestigenController(
    ZwemclubContext context,
    UserManager<Gebruiker> userManager,
    IInschrijvingBevestigingMailService mailService,
    ILogger<InschrijvingenBevestigenController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? wedstrijdId)
    {
        var gebruikerId = userManager.GetUserId(User);
        if (gebruikerId == null) return Unauthorized();

        var inschrijvingen = await TeBevestigen(gebruikerId)
            .OrderBy(i => i.WedstrijdReeks.Wedstrijd.Datum)
            .ThenBy(i => i.WedstrijdReeks.Wedstrijd.Naam)
            .ThenBy(i => i.WedstrijdReeks.Startuur)
            .ThenBy(i => i.Zwemmer.Naam).ThenBy(i => i.Zwemmer.Voornaam)
            .Select(MapperProfile.InschrijvingTeBevestigen).ToListAsync();

        return View(MapperProfile.NaarInschrijvingBevestigenOverzicht(inschrijvingen, wedstrijdId));
    }

    [HttpGet]
    public async Task<IActionResult> Bevestigen(int id, int? wedstrijdId)
    {
        var gebruikerId = userManager.GetUserId(User);
        if (gebruikerId == null) return Unauthorized();
        var inschrijving = await TeBevestigen(gebruikerId).Where(i => i.Id == id)
            .Select(MapperProfile.InschrijvingTeBevestigen).SingleOrDefaultAsync();
        if (inschrijving == null) return NotFound();
        ViewData["FilterWedstrijdId"] = wedstrijdId;
        return View(inschrijving);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Bevestigen(int id, int? wedstrijdId, bool bevestigd)
    {
        var gebruikerId = userManager.GetUserId(User);
        if (gebruikerId == null) return Unauthorized();
        if (!bevestigd) return BadRequest();

        int gewijzigd;
        try
        {
            var nu = DateTime.Now;
            // Eén voorwaardelijke update voorkomt dat annuleren of dubbel bevestigen tegelijk slaagt.
            gewijzigd = await TeBevestigen(gebruikerId).Where(i => i.Id == id)
                .ExecuteUpdateAsync(wijziging => wijziging.SetProperty(i => i.DatumDefinitief, nu));
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Bevestigen van inschrijving {InschrijvingId} is mislukt.", id);
            TempData["BevestigingMelding"] = "De inschrijving kon niet worden bevestigd. Probeer opnieuw.";
            TempData["BevestigingWaarschuwing"] = true;
            return RedirectToAction(nameof(Index), new { wedstrijdId });
        }

        if (gewijzigd != 1)
        {
            TempData["BevestigingMelding"] = "Deze inschrijving is niet meer beschikbaar om te bevestigen.";
            TempData["BevestigingWaarschuwing"] = true;
            return RedirectToAction(nameof(Index), new { wedstrijdId });
        }

        var mailsGelukt = await mailService.VerstuurAsync(id);
        TempData["BevestigingMelding"] = mailsGelukt
            ? "De inschrijving is definitief bevestigd. De betrokkenen zijn per e-mail verwittigd."
            : "De inschrijving is definitief bevestigd, maar niet alle e-mails konden worden verstuurd. Controleer de contactgegevens en e-mailinstellingen.";
        TempData["BevestigingWaarschuwing"] = !mailsGelukt;
        return RedirectToAction(nameof(Index), new { wedstrijdId });
    }

    private IQueryable<InschrijvingWedstrijd> TeBevestigen(string gebruikerId)
    {
        var query = context.InschrijvingWedstrijden.AsNoTracking().Where(i =>
            !i.IsVerwijderd && i.DatumAnnulatie == null && i.DatumDefinitief == null &&
            !i.WedstrijdReeks.IsVerwijderd && !i.WedstrijdReeks.Wedstrijd.IsVerwijderd &&
            i.Zwemmer.IsActief && i.Zwemmer.IsVerwijderd != true);

        if (!User.IsInRole("Voorzitter"))
        {
            var vandaag = DateOnly.FromDateTime(DateTime.Today);
            query = query.Where(i => context.TrainerGroepen.Any(g => g.TrainerId == gebruikerId &&
                g.ZwemmerId == i.ZwemmerId && g.DatumVanaf <= vandaag && g.DatumTot > vandaag));
        }
        return query;
    }
}

using System.Data;
using System.Data.Common;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Voorzitter")]
public class WedstrijdVerwijderenController(ZwemclubContext context, ILogger<WedstrijdVerwijderenController> logger) : Controller
{
    private const int MaxSelectie = 100;

    [HttpGet]
    public async Task<IActionResult> Meerdere([FromQuery] int[] ids)
    {
        ids = ids.Distinct().ToArray();
        if (!ModelState.IsValid || ids.Length == 0 || ids.Length > MaxSelectie)
        {
            TempData["Melding"] = $"Selecteer minstens één en maximaal {MaxSelectie} wedstrijden om te verwijderen.";
            return RedirectToAction("Index", "WedstrijdBeheer");
        }

        var wedstrijden = await context.Wedstrijden.AsNoTracking()
            .Where(w => ids.Contains(w.Id) && !w.IsVerwijderd)
            .OrderBy(w => w.Datum).ThenBy(w => w.Naam).ToListAsync();
        if (wedstrijden.Count != ids.Length)
        {
            TempData["Melding"] = "Een of meer geselecteerde wedstrijden zijn niet meer beschikbaar. Maak je selectie opnieuw.";
            return RedirectToAction("Index", "WedstrijdBeheer");
        }

        ViewData["InschrijvingenPerWedstrijd"] = await InschrijvingenPerWedstrijd(ids);
        ViewData["CarpoolsPerWedstrijd"] = await CarpoolsPerWedstrijd(ids);
        return View(wedstrijden);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BevestigMeerdere(int[] ids)
    {
        ids = ids.Distinct().ToArray();
        if (!ModelState.IsValid || ids.Length == 0 || ids.Length > MaxSelectie) return BadRequest();

        try
        {
            await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var wedstrijden = await context.Wedstrijden
                .Where(w => ids.Contains(w.Id) && !w.IsVerwijderd).ToListAsync();
            if (wedstrijden.Count != ids.Length)
            {
                TempData["Melding"] = "Een of meer geselecteerde wedstrijden zijn niet meer beschikbaar. Maak je selectie opnieuw.";
                return RedirectToAction("Index", "WedstrijdBeheer");
            }

            var inschrijvingen = await InschrijvingenPerWedstrijd(ids);
            var carpools = await CarpoolsPerWedstrijd(ids);
            if (inschrijvingen.Count > 0 || carpools.Count > 0)
            {
                TempData["Melding"] = "Er is niets verwijderd: minstens één geselecteerde wedstrijd heeft actieve inschrijvingen of aankomende carpools.";
                return RedirectToAction("Index", "WedstrijdBeheer");
            }

            foreach (var wedstrijd in wedstrijden) wedstrijd.IsVerwijderd = true;
            await context.SaveChangesAsync();
            await transactie.CommitAsync();
            TempData["Melding"] = $"{wedstrijden.Count} {(wedstrijden.Count == 1 ? "wedstrijd is" : "wedstrijden zijn")} verwijderd uit het overzicht.";
            return RedirectToAction("Index", "WedstrijdBeheer");
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Verwijderen van geselecteerde wedstrijden is mislukt.");
            TempData["Melding"] = "De wedstrijden konden niet worden verwijderd. Probeer opnieuw.";
            return RedirectToAction("Index", "WedstrijdBeheer");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index(int id)
    {
        var wedstrijd = await context.Wedstrijden.AsNoTracking()
            .SingleOrDefaultAsync(w => w.Id == id && !w.IsVerwijderd);
        if (wedstrijd == null) return NotFound();

        ViewData["ActieveInschrijvingen"] = await AantalActieveInschrijvingen(id);
        ViewData["ActieveCarpools"] = await AantalActieveCarpools(id);
        return View(wedstrijd);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Bevestigen(int id)
    {
        try
        {
            await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var wedstrijd = await context.Wedstrijden.SingleOrDefaultAsync(w => w.Id == id && !w.IsVerwijderd);
            if (wedstrijd == null) return NotFound();

            if (await AantalActieveInschrijvingen(id) > 0 || await AantalActieveCarpools(id) > 0)
            {
                TempData["VerwijderFout"] = "Deze wedstrijd kan niet verwijderd worden zolang er actieve inschrijvingen of carpools aan gekoppeld zijn.";
                return RedirectToAction(nameof(Index), new { id });
            }

            wedstrijd.IsVerwijderd = true;
            await context.SaveChangesAsync();
            await transactie.CommitAsync();
            TempData["Melding"] = "De wedstrijd is verwijderd uit het overzicht.";
            return RedirectToAction("Index", "WedstrijdBeheer");
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Verwijderen van wedstrijd {WedstrijdId} is mislukt.", id);
            TempData["VerwijderFout"] = "De wedstrijd kon niet worden verwijderd. Probeer opnieuw.";
            return RedirectToAction(nameof(Index), new { id });
        }
    }

    private Task<int> AantalActieveInschrijvingen(int id) => context.InschrijvingWedstrijden
        .CountAsync(i => i.WedstrijdReeks.WedstrijdId == id && !i.IsVerwijderd && i.DatumAnnulatie == null);

    private Task<int> AantalActieveCarpools(int id) => context.Carpools
        .CountAsync(c => c.WedstrijdId == id && c.IsVerwijderd != true && c.VertrekUur > DateTime.Now);

    private Task<Dictionary<int, int>> InschrijvingenPerWedstrijd(int[] ids) => context.InschrijvingWedstrijden
        .Where(i => ids.Contains(i.WedstrijdReeks.WedstrijdId) && !i.IsVerwijderd && i.DatumAnnulatie == null)
        .GroupBy(i => i.WedstrijdReeks.WedstrijdId).ToDictionaryAsync(g => g.Key, g => g.Count());

    private Task<Dictionary<int, int>> CarpoolsPerWedstrijd(int[] ids) => context.Carpools
        .Where(c => ids.Contains(c.WedstrijdId) && c.IsVerwijderd != true && c.VertrekUur > DateTime.Now)
        .GroupBy(c => c.WedstrijdId).ToDictionaryAsync(g => g.Key, g => g.Count());
}

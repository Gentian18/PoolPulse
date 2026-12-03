using Microsoft.AspNetCore.Mvc.Rendering;
using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Voorzitter")]
public class WedstrijdReeksenController(ZwemclubContext context) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int wedstrijdId)
    {
        var wedstrijd = await context.Wedstrijden.AsNoTracking()
            .SingleOrDefaultAsync(w => w.Id == wedstrijdId && !w.IsVerwijderd);
        if (wedstrijd == null) return NotFound();

        var model = new WedstrijdReeksenViewModel
        {
            WedstrijdId = wedstrijd.Id,
            WedstrijdNaam = wedstrijd.Naam,
            WedstrijdDatum = wedstrijd.Datum,
            Reeksen = await context.WedstrijdReeksen.AsNoTracking()
                .Where(r => r.WedstrijdId == wedstrijdId && !r.IsVerwijderd)
                .OrderBy(r => r.Startuur).ThenBy(r => r.Id)
                .Select(MapperProfile.ReeksBeheerOverzicht).ToListAsync()
        };
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Toevoegen(int wedstrijdId)
    {
        var wedstrijd = await context.Wedstrijden.AsNoTracking()
            .SingleOrDefaultAsync(w => w.Id == wedstrijdId && !w.IsVerwijderd);
        if (wedstrijd == null) return NotFound();
        var model = new WedstrijdReeksFormulierViewModel { WedstrijdId = wedstrijd.Id, WedstrijdNaam = wedstrijd.Naam };
        await VulKeuzes(model);
        return View("Formulier", model);
    }

    [HttpGet]
    public async Task<IActionResult> Aanpassen(int wedstrijdId, int id)
    {
        var reeks = await context.WedstrijdReeksen.AsNoTracking().Include(r => r.Wedstrijd)
            .SingleOrDefaultAsync(r => r.Id == id && r.WedstrijdId == wedstrijdId && !r.IsVerwijderd && !r.Wedstrijd.IsVerwijderd);
        if (reeks == null) return NotFound();
        var model = MapperProfile.NaarReeksFormulier(reeks);
        await VulKeuzes(model);
        return View("Formulier", model);
    }

    [HttpPost]
    public async Task<IActionResult> Opslaan(int wedstrijdId, int? id, WedstrijdReeksFormulierViewModel model)
    {
        var wedstrijd = await context.Wedstrijden.AsNoTracking()
            .SingleOrDefaultAsync(w => w.Id == wedstrijdId && !w.IsVerwijderd);
        if (wedstrijd == null) return NotFound();
        WedstrijdReeks? reeks = null;
        if (id.HasValue)
        {
            reeks = await context.WedstrijdReeksen
                .SingleOrDefaultAsync(r => r.Id == id.Value && r.WedstrijdId == wedstrijdId && !r.IsVerwijderd);
            if (reeks == null) return NotFound();
        }

        if (model.ReeksTypeId.HasValue && !await context.ReeksTypes.AnyAsync(t => t.Id == model.ReeksTypeId && !t.IsVerwijderd))
            ModelState.AddModelError(nameof(model.ReeksTypeId), "Kies een geldig type reeks.");
        if (model.GeslachtId.HasValue && !await context.Geslachten.AnyAsync(g => g.Id == model.GeslachtId && !g.IsVerwijderd))
            ModelState.AddModelError(nameof(model.GeslachtId), "Kies een geldig geslacht.");

        if (reeks != null && model.Capaciteit.HasValue)
        {
            var actieveInschrijvingen = await context.InschrijvingWedstrijden.CountAsync(inschrijving =>
                inschrijving.WedstrijdReeksId == reeks.Id &&
                !inschrijving.IsVerwijderd && inschrijving.DatumAnnulatie == null &&
                inschrijving.Zwemmer.IsVerwijderd != true);

            if (model.Capaciteit.Value < actieveInschrijvingen)
                ModelState.AddModelError(nameof(model.Capaciteit),
                    $"De capaciteit kan niet lager zijn dan het aantal actieve inschrijvingen ({actieveInschrijvingen}).");
        }

        if (!ModelState.IsValid)
        {
            model.WedstrijdId = wedstrijdId;
            model.Id = id;
            model.WedstrijdNaam = wedstrijd.Naam;
            await VulKeuzes(model);
            return View("Formulier", model);
        }

        if (reeks == null)
        {
            reeks = new WedstrijdReeks { WedstrijdId = wedstrijdId };
            context.WedstrijdReeksen.Add(reeks);
        }
        MapperProfile.WerkWedstrijdReeksBij(model, reeks);
        await context.SaveChangesAsync();
        TempData["ReeksMelding"] = id.HasValue ? "De reeks is aangepast." : "De reeks is toegevoegd.";
        return RedirectToAction(nameof(Index), new { wedstrijdId });
    }

    private async Task VulKeuzes(WedstrijdReeksFormulierViewModel model)
    {
        model.ReeksTypes = await context.ReeksTypes.AsNoTracking().Where(t => !t.IsVerwijderd)
            .OrderBy(t => t.Naam).Select(t => new SelectListItem { Value = t.Id.ToString(), Text = t.Naam }).ToListAsync();
        model.Geslachten = await context.Geslachten.AsNoTracking().Where(g => !g.IsVerwijderd)
            .OrderBy(g => g.Naam).Select(g => new SelectListItem { Value = g.Id.ToString(), Text = g.Naam }).ToListAsync();
    }
}

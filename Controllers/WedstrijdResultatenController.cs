using System.Data.Common;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Trainer,Voorzitter")]
public class WedstrijdResultatenController(
    ZwemclubContext context,
    UserManager<Gebruiker> userManager,
    ILogger<WedstrijdResultatenController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? wedstrijdId, int? reeksId)
    {
        var trainerId = userManager.GetUserId(User);
        if (trainerId == null) return Unauthorized();

        return View(await MaakOverzichtAsync(trainerId, wedstrijdId, reeksId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Opslaan(WedstrijdResultatenViewModel model)
    {
        var trainerId = userManager.GetUserId(User);
        if (trainerId == null) return Unauthorized();
        if (model.WedstrijdId == null || model.ReeksId == null) return BadRequest();

        var genormaliseerdeTijden = ValideerTijden(model.Zwemmers);
        if (!ModelState.IsValid)
        {
            var overzicht = await MaakOverzichtAsync(trainerId, model.WedstrijdId, model.ReeksId);
            // De ingevulde waarden blijven staan zodat de trainer enkel de fouten moet verbeteren.
            overzicht.Zwemmers = model.Zwemmers.Join(overzicht.Zwemmers, ingevuld => ingevuld.InschrijvingId,
                bestaand => bestaand.InschrijvingId, (ingevuld, bestaand) =>
                {
                    ingevuld.ZwemmerNaam = bestaand.ZwemmerNaam;
                    return ingevuld;
                }).ToList();
            return View(nameof(Index), overzicht);
        }

        var inschrijvingen = await Resultaatbaar(context.InschrijvingWedstrijden, trainerId)
            .Where(i => i.WedstrijdReeksId == model.ReeksId && i.WedstrijdReeks.WedstrijdId == model.WedstrijdId)
            .ToDictionaryAsync(i => i.Id);

        if (model.Zwemmers.Count == 0 || model.Zwemmers.Any(z => !inschrijvingen.ContainsKey(z.InschrijvingId)))
        {
            ZetMelding("Niet alle zwemmers konden worden bijgewerkt. Controleer de reeks en probeer opnieuw.", true);
            return RedirectToAction(nameof(Index), new { model.WedstrijdId, model.ReeksId });
        }

        foreach (var zwemmer in model.Zwemmers)
        {
            var inschrijving = inschrijvingen[zwemmer.InschrijvingId];
            inschrijving.BehaaldeTijd = genormaliseerdeTijden.GetValueOrDefault(zwemmer.InschrijvingId);
            inschrijving.BehaaldePlaats = string.IsNullOrWhiteSpace(zwemmer.Plaats)
                ? null : int.Parse(zwemmer.Plaats.Trim()).ToString();
        }

        try
        {
            await context.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException)
        {
            logger.LogWarning(ex, "Opslaan van resultaten voor reeks {ReeksId} is mislukt.", model.ReeksId);
            ZetMelding("De resultaten konden niet worden opgeslagen. Probeer opnieuw.", true);
            return RedirectToAction(nameof(Index), new { model.WedstrijdId, model.ReeksId });
        }

        ZetMelding("De resultaten zijn opgeslagen en staan op de publieke wedstrijdpagina.", false);
        return RedirectToAction(nameof(Index), new { model.WedstrijdId, model.ReeksId });
    }

    private Dictionary<int, string> ValideerTijden(List<ResultaatZwemmerViewModel> zwemmers)
    {
        var tijden = new Dictionary<int, string>();
        for (var index = 0; index < zwemmers.Count; index++)
        {
            var invoer = zwemmers[index].Tijd;
            if (string.IsNullOrWhiteSpace(invoer)) continue;

            if (ResultaatTijd.TryNormaliseer(invoer, out var tijd))
                tijden[zwemmers[index].InschrijvingId] = tijd;
            else if (ModelState.GetFieldValidationState($"Zwemmers[{index}].Tijd") != ModelValidationState.Invalid)
                ModelState.AddModelError($"Zwemmers[{index}].Tijd", "Een tijd moet groter zijn dan 00,00.");
        }
        return tijden;
    }

    private async Task<WedstrijdResultatenViewModel> MaakOverzichtAsync(string trainerId, int? wedstrijdId, int? reeksId)
    {
        var inschrijvingen = Resultaatbaar(context.InschrijvingWedstrijden.AsNoTracking(), trainerId);
        var overzicht = new WedstrijdResultatenViewModel
        {
            Wedstrijden = await context.Wedstrijden.AsNoTracking()
                .Where(w => inschrijvingen.Any(i => i.WedstrijdReeks.WedstrijdId == w.Id))
                .OrderByDescending(w => w.Datum).ThenBy(w => w.Naam)
                .Select(MapperProfile.ResultaatWedstrijd).ToListAsync()
        };

        if (!overzicht.Wedstrijden.Any(w => w.Id == wedstrijdId)) return overzicht;
        overzicht.WedstrijdId = wedstrijdId;
        overzicht.Reeksen = await context.WedstrijdReeksen.AsNoTracking()
            .Where(r => r.WedstrijdId == wedstrijdId && inschrijvingen.Any(i => i.WedstrijdReeksId == r.Id))
            .OrderBy(r => r.Startuur).ThenBy(r => r.Id)
            .Select(MapperProfile.ResultaatReeks).ToListAsync();

        if (!overzicht.Reeksen.Any(r => r.Id == reeksId)) return overzicht;
        overzicht.ReeksId = reeksId;
        overzicht.Zwemmers = await inschrijvingen.Where(i => i.WedstrijdReeksId == reeksId)
            .OrderBy(i => i.Zwemmer.Naam).ThenBy(i => i.Zwemmer.Voornaam)
            .Select(MapperProfile.ResultaatZwemmer).ToListAsync();
        return overzicht;
    }

    private IQueryable<InschrijvingWedstrijd> Resultaatbaar(IQueryable<InschrijvingWedstrijd> bron, string trainerId)
    {
        var nu = DateTime.Now;
        var vandaag = DateOnly.FromDateTime(nu);
        // Startuur wordt als "HH:mm" bewaard, dus een tekstvergelijking volgt de volgorde van de tijd.
        var huidigUur = nu.ToString("HH:mm");
        bool isVoorzitter = User.IsInRole("Voorzitter");
        return bron.Where(i =>
            !i.IsVerwijderd && i.DatumAnnulatie == null && i.DatumDefinitief != null &&
            !i.WedstrijdReeks.IsVerwijderd && !i.WedstrijdReeks.Wedstrijd.IsVerwijderd &&
            (i.WedstrijdReeks.Wedstrijd.Datum < vandaag ||
                (i.WedstrijdReeks.Wedstrijd.Datum == vandaag && string.Compare(i.WedstrijdReeks.Startuur, huidigUur) <= 0)) &&
            i.Zwemmer.IsActief && i.Zwemmer.IsVerwijderd != true &&
            (isVoorzitter || i.Zwemmer.TrainersAlsZwemmer.Any(g => g.TrainerId == trainerId && g.DatumVanaf <= vandaag && g.DatumTot > vandaag)));
    }

    private void ZetMelding(string melding, bool isWaarschuwing)
    {
        TempData["ResultaatMelding"] = melding;
        TempData["ResultaatWaarschuwing"] = isWaarschuwing;
    }
}

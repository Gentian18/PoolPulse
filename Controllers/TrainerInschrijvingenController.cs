using System.Data;
using System.Data.Common;
using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Trainer,Voorzitter")]
public class TrainerInschrijvingenController(
    ZwemclubContext context, UserManager<Gebruiker> userManager, IEmailService emailService,
    ILogger<TrainerInschrijvingenController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? wedstrijdId, int? reeksId)
    {
        var trainerId = userManager.GetUserId(User);
        if (trainerId == null) return Unauthorized();
        var model = new TrainerInschrijvingViewModel { WedstrijdId = wedstrijdId, ReeksId = reeksId };
        await VulKeuzesAsync(model, trainerId);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Inschrijven(TrainerInschrijvingViewModel model)
    {
        var trainerId = userManager.GetUserId(User);
        if (trainerId == null) return Unauthorized();
        bool isVoorzitter = User.IsInRole("Voorzitter");
        var ids = model.ZwemmerIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
        if (!model.WedstrijdId.HasValue || !model.ReeksId.HasValue || ids.Count == 0)
            ModelState.AddModelError("", "Kies een wedstrijd, een reeks en minstens één zwemmer.");

        if (!ModelState.IsValid)
        {
            await VulKeuzesAsync(model, trainerId);
            return View("Index", model);
        }

        List<Gebruiker> zwemmers = [];
        WedstrijdReeks? reeks;
        // Serializable voorkomt dat twee trainers tegelijk dezelfde vrije plaatsen innemen.
        try
        {
        await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            reeks = await context.WedstrijdReeksen.Include(r => r.Wedstrijd).Include(r => r.ReeksType)
                .SingleOrDefaultAsync(r => r.Id == model.ReeksId && r.WedstrijdId == model.WedstrijdId &&
                    !r.IsVerwijderd && !r.Wedstrijd.IsVerwijderd);
            var vandaag = DateOnly.FromDateTime(DateTime.Today);
            if (reeks == null || reeks.Wedstrijd.DeadlineInschrijven <= DateTime.Now)
                ModelState.AddModelError("", "Deze reeks bestaat niet meer of de inschrijfdeadline is verstreken.");

            zwemmers = await context.TrainerGroepen.Where(g => (isVoorzitter || g.TrainerId == trainerId) &&
                    g.DatumVanaf <= vandaag && g.DatumTot > vandaag && ids.Contains(g.ZwemmerId) &&
                    g.Zwemmer.IsActief && g.Zwemmer.IsVerwijderd != true)
                .Select(g => g.Zwemmer).Distinct().ToListAsync();
            if (zwemmers.Count != ids.Count)
                ModelState.AddModelError("", "Je kunt alleen actieve zwemmers uit je eigen groep inschrijven.");

            if (reeks != null)
            {
                var actief = context.InschrijvingWedstrijden.Where(i => i.WedstrijdReeksId == reeks.Id &&
                    !i.IsVerwijderd && i.DatumAnnulatie == null && i.Zwemmer.IsVerwijderd != true);
                if (await actief.AnyAsync(i => ids.Contains(i.ZwemmerId)))
                    ModelState.AddModelError("", "Een geselecteerde zwemmer is al ingeschreven voor deze reeks.");
                if (await actief.CountAsync() + ids.Count > reeks.MaxAantalInschrijvingen)
                    ModelState.AddModelError("", "Er zijn niet genoeg vrije plaatsen voor deze selectie.");
            }

            if (!ModelState.IsValid)
            {
                await transactie.RollbackAsync();
                await VulKeuzesAsync(model, trainerId);
                return View("Index", model);
            }

            var datum = DateTime.Now;
            context.InschrijvingWedstrijden.AddRange(ids.Select(id => MapperProfile.NaarNieuweInschrijving(id, reeks!.Id, datum)));
            await context.SaveChangesAsync();
            await transactie.CommitAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException)
        {
            logger.LogWarning(ex, "Opslaan van wedstrijdinschrijvingen is mislukt.");
            context.ChangeTracker.Clear();
            ModelState.AddModelError("", "De inschrijvingen konden niet worden opgeslagen. Controleer de beschikbare plaatsen en probeer opnieuw.");
            await VulKeuzesAsync(model, trainerId);
            return View("Index", model);
        }

        var mailGelukt = true;
        foreach (var zwemmer in zwemmers)
        {
            if (string.IsNullOrWhiteSpace(zwemmer.Email)) { mailGelukt = false; continue; }
            try
            {
                await emailService.VerstuurAsync(zwemmer.Email, $"Inschrijving voor {reeks!.Wedstrijd.Naam}",
                    $"Dag {zwemmer.Voornaam},\n\nJe trainer heeft je ingeschreven voor een wedstrijdreeks.\n\n" +
                    $"Wedstrijd: {reeks.Wedstrijd.Naam}\nDatum: {reeks.Wedstrijd.Datum:dd/MM/yyyy}\n" +
                    $"Reeks: {reeks.ReeksType.Naam}\nStartuur: {reeks.Startuur}\n\nSportieve groeten,\nPoolPulse");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "De bevestigingsmail voor een wedstrijdinschrijving kon niet worden verstuurd.");
                mailGelukt = false;
            }
        }
        TempData["TrainerInschrijvingMelding"] = mailGelukt
            ? $"{ids.Count} {(ids.Count == 1 ? "zwemmer is" : "zwemmers zijn")} ingeschreven."
            : $"{ids.Count} {(ids.Count == 1 ? "zwemmer is" : "zwemmers zijn")} ingeschreven, maar niet alle e-mails konden worden verstuurd.";
        return RedirectToAction(nameof(Index), new { wedstrijdId = model.WedstrijdId, reeksId = model.ReeksId });
    }

    private async Task VulKeuzesAsync(TrainerInschrijvingViewModel model, string trainerId)
    {
        var nu = DateTime.Now;
        var vandaag = DateOnly.FromDateTime(nu);
        bool isVoorzitter = User.IsInRole("Voorzitter");
        model.Wedstrijden = await context.Wedstrijden.AsNoTracking()
            .Where(w => !w.IsVerwijderd && w.DeadlineInschrijven > nu)
            .OrderBy(w => w.Datum).ThenBy(w => w.Naam).Select(MapperProfile.InschrijvingWedstrijd).ToListAsync();
        if (!model.Wedstrijden.Any(w => w.Id == model.WedstrijdId)) model.WedstrijdId = model.Wedstrijden.FirstOrDefault()?.Id;
        model.Reeksen = await context.WedstrijdReeksen.AsNoTracking()
            .Where(r => !r.IsVerwijderd && r.WedstrijdId == model.WedstrijdId)
            .OrderBy(r => r.Startuur).ThenBy(r => r.Id).Select(MapperProfile.InschrijvingReeks).ToListAsync();
        if (!model.Reeksen.Any(r => r.Id == model.ReeksId)) model.ReeksId = model.Reeksen.FirstOrDefault()?.Id;
        // De genormaliseerde keuzes moeten ook in de formulierwaarden terechtkomen.
        ModelState.Remove(nameof(model.WedstrijdId));
        ModelState.Remove(nameof(model.ReeksId));
        model.Zwemmers = await context.TrainerGroepen.AsNoTracking()
            .Where(g => (isVoorzitter || g.TrainerId == trainerId) && g.DatumVanaf <= vandaag && g.DatumTot > vandaag &&
                g.Zwemmer.IsActief && g.Zwemmer.IsVerwijderd != true)
            .Select(g => g.Zwemmer).Distinct().OrderBy(z => z.Naam).ThenBy(z => z.Voornaam)
            .Select(MapperProfile.InschrijvingZwemmer).ToListAsync();
        var alIngeschreven = await context.InschrijvingWedstrijden.AsNoTracking()
            .Where(i => i.WedstrijdReeksId == model.ReeksId && !i.IsVerwijderd && i.DatumAnnulatie == null)
            .Select(i => i.ZwemmerId).ToListAsync();
        foreach (var zwemmer in model.Zwemmers) zwemmer.AlIngeschreven = alIngeschreven.Contains(zwemmer.Id);
    }
}

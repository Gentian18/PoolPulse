using System.Data;
using System.Data.Common;
using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Trainer")]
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

            zwemmers = await context.TrainerGroepen.Where(g => g.TrainerId == trainerId &&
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
        var zwemmersZonderOntvangers = new List<string>();
        foreach (var zwemmer in zwemmers)
        {
            try
            {
                var ouders = await context.VoogdZwemmers.AsNoTracking()
                    .Where(k => k.ZwemmerId == zwemmer.Id && k.Voogd.IsActief && k.Voogd.IsVerwijderd != true &&
                        context.UserRoles.Any(ur => ur.UserId == k.VoogdId &&
                            context.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == "OUDER")))
                    .Select(k => k.Voogd.Email).ToListAsync();
                var ontvangers = ouders.Prepend(zwemmer.Email)
                    .Where(email => !string.IsNullOrWhiteSpace(email))
                    .Select(email => email!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (ontvangers.Count == 0)
                {
                    zwemmersZonderOntvangers.Add($"{zwemmer.Voornaam} {zwemmer.Naam}".Trim());
                    continue;
                }
                var bericht = $"Een trainer heeft een zwemmer ingeschreven voor een wedstrijdreeks.\n\n" +
                    $"Zwemmer: {zwemmer.Voornaam} {zwemmer.Naam}\n" +
                    $"Wedstrijd: {reeks!.Wedstrijd.Naam}\nDatum: {reeks.Wedstrijd.Datum:dd/MM/yyyy}\n" +
                    $"Reeks: {reeks.ReeksType.Naam}\nStartuur: {reeks.Startuur}\n\nSportieve groeten,\nPoolPulse";
                foreach (var ontvanger in ontvangers)
                {
                    try { await emailService.VerstuurAsync(ontvanger, $"Inschrijving voor {reeks.Wedstrijd.Naam}", bericht); }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Een mail voor een wedstrijdinschrijving kon niet worden verstuurd.");
                        mailGelukt = false;
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "De bevestigingsmail voor een wedstrijdinschrijving kon niet worden verstuurd.");
                mailGelukt = false;
            }
        }
        var melding = $"{ids.Count} {(ids.Count == 1 ? "zwemmer is" : "zwemmers zijn")} ingeschreven.";
        if (zwemmersZonderOntvangers.Count > 0)
            melding += $" Voor {string.Join(", ", zwemmersZonderOntvangers)} is geen e-mailadres beschikbaar bij de zwemmer of gekoppelde actieve ouders; er is geen e-mail verstuurd.";
        if (!mailGelukt)
            melding += " Niet alle e-mails konden worden verstuurd.";
        TempData["TrainerInschrijvingMelding"] = melding;
        TempData["TrainerInschrijvingWaarschuwing"] = zwemmersZonderOntvangers.Count > 0 || !mailGelukt;
        return RedirectToAction(nameof(Index), new { wedstrijdId = model.WedstrijdId, reeksId = model.ReeksId });
    }

    private async Task VulKeuzesAsync(TrainerInschrijvingViewModel model, string trainerId)
    {
        var nu = DateTime.Now;
        var vandaag = DateOnly.FromDateTime(nu);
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
            .Where(g => g.TrainerId == trainerId && g.DatumVanaf <= vandaag && g.DatumTot > vandaag &&
                g.Zwemmer.IsActief && g.Zwemmer.IsVerwijderd != true)
            .Select(g => g.Zwemmer).Distinct().OrderBy(z => z.Naam).ThenBy(z => z.Voornaam)
            .Select(MapperProfile.InschrijvingZwemmer).ToListAsync();
        var alIngeschreven = await context.InschrijvingWedstrijden.AsNoTracking()
            .Where(i => i.WedstrijdReeksId == model.ReeksId && !i.IsVerwijderd && i.DatumAnnulatie == null)
            .Select(i => i.ZwemmerId).ToListAsync();
        foreach (var zwemmer in model.Zwemmers) zwemmer.AlIngeschreven = alIngeschreven.Contains(zwemmer.Id);
    }
}

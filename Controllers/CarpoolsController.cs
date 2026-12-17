using System.Data;
using System.Data.Common;
using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [Authorize]
    public class CarpoolsController(IUnitOfWork unitOfWork, UserManager<Gebruiker> userManager, ZwemclubContext context, ILogger<CarpoolsController> logger) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(int? wedstrijdId)
        {
            var gebruikerId = userManager.GetUserId(User);
            if (gebruikerId == null) return Unauthorized();
            ViewData["GebruikerId"] = gebruikerId;
            var wedstrijden = await unitOfWork.Wedstrijden.GetPubliekOverzichtAsync();
            if (wedstrijdId != null && !wedstrijden.Any(wedstrijd => wedstrijd.Id == wedstrijdId))
            {
                return NotFound();
            }

            return View(new CarpoolLijstViewModel
            {
                WedstrijdId = wedstrijdId,
                Wedstrijden = wedstrijden,
                Carpools = await unitOfWork.Carpools.GetOverzichtAsync(wedstrijdId, gebruikerId)
            });
        }

        [HttpGet]
        [Authorize(Roles = "Ouder,Zwemmer,Voorzitter")]
        public async Task<IActionResult> Toevoegen(int? wedstrijdId)
        {
            var nu = DateTime.Now;
            var formulier = new CarpoolToevoegenViewModel
            {
                WedstrijdId = wedstrijdId,
                VertrekUur = new DateTime(nu.Year, nu.Month, nu.Day, nu.Hour, nu.Minute, 0).AddMinutes(1),
                Wedstrijden = (await unitOfWork.Wedstrijden.GetPubliekOverzichtAsync())
                    .Where(wedstrijd => wedstrijd.Datum >= DateOnly.FromDateTime(nu)).ToList()
            };
            return View(formulier);
        }

        [HttpPost]
        [Authorize(Roles = "Ouder,Zwemmer,Voorzitter")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toevoegen(CarpoolToevoegenViewModel formulier)
        {
            string? chauffeurId = userManager.GetUserId(User);
            if (chauffeurId == null) return Unauthorized();

            var nu = DateTime.Now;
            formulier.Wedstrijden = (await unitOfWork.Wedstrijden.GetPubliekOverzichtAsync())
                .Where(wedstrijd => wedstrijd.Datum >= DateOnly.FromDateTime(nu)).ToList();
            var wedstrijd = formulier.Wedstrijden.FirstOrDefault(wedstrijd => wedstrijd.Id == formulier.WedstrijdId);
            if (formulier.WedstrijdId != null && wedstrijd == null)
            {
                ModelState.AddModelError(nameof(formulier.WedstrijdId), "Kies een beschikbare wedstrijd die nog niet voorbij is.");
            }
            if (formulier.VertrekUur != null && formulier.VertrekUur <= nu)
            {
                ModelState.AddModelError(nameof(formulier.VertrekUur), "Kies een vertrekmoment in de toekomst.");
            }
            if (wedstrijd != null && formulier.VertrekUur != null
                && DateOnly.FromDateTime(formulier.VertrekUur.Value) > wedstrijd.Datum)
            {
                ModelState.AddModelError(nameof(formulier.VertrekUur), "Het vertrek kan niet na de wedstrijddatum plaatsvinden.");
            }

            if (!ModelState.IsValid) return View(formulier);

            try
            {
                // Houd de wedstrijd vast tot de carpool is opgeslagen. Verwijderen gebruikt
                // dezelfde isolatie, zodat beide acties niet langs elkaar heen kunnen werken.
                await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var actueleWedstrijd = await context.Wedstrijden.AsNoTracking()
                    .SingleOrDefaultAsync(w => w.Id == formulier.WedstrijdId && !w.IsVerwijderd);
                var huidigMoment = DateTime.Now;
                if (actueleWedstrijd == null || actueleWedstrijd.Datum < DateOnly.FromDateTime(huidigMoment))
                {
                    await transactie.RollbackAsync();
                    ModelState.AddModelError("", "Deze wedstrijd is niet meer beschikbaar. Kies een andere wedstrijd.");
                }
                else if (formulier.VertrekUur <= huidigMoment || DateOnly.FromDateTime(formulier.VertrekUur!.Value) > actueleWedstrijd.Datum)
                {
                    await transactie.RollbackAsync();
                    ModelState.AddModelError(nameof(formulier.VertrekUur), "Kies een vertrekmoment in de toekomst, uiterlijk op de wedstrijddatum.");
                }
                else
                {
                    unitOfWork.Carpools.Add(MapperProfile.NaarCarpool(formulier, chauffeurId));
                    await unitOfWork.SaveChangesAsync();
                    await transactie.CommitAsync();
                }
            }
            catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
            {
                logger.LogWarning(ex, "Opslaan van een carpool is mislukt voor wedstrijd {WedstrijdId}.", formulier.WedstrijdId);
                context.ChangeTracker.Clear();
                ModelState.AddModelError("", "De carpool kon niet worden opgeslagen. Controleer of de wedstrijd nog beschikbaar is en probeer opnieuw.");
            }

            if (!ModelState.IsValid)
            {
                formulier.Wedstrijden = (await unitOfWork.Wedstrijden.GetPubliekOverzichtAsync())
                    .Where(w => w.Datum >= DateOnly.FromDateTime(DateTime.Now)).ToList();
                return View(formulier);
            }

            TempData["Melding"] = "Je carpool is aangemaakt.";
            return RedirectToAction(nameof(Index), new { wedstrijdId = formulier.WedstrijdId });
        }
    }
}

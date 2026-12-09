using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [Authorize]
    public class CarpoolsController(IUnitOfWork unitOfWork, UserManager<Gebruiker> userManager) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(int? wedstrijdId)
        {
            var wedstrijden = await unitOfWork.Wedstrijden.GetPubliekOverzichtAsync();
            if (wedstrijdId != null && !wedstrijden.Any(wedstrijd => wedstrijd.Id == wedstrijdId))
            {
                return NotFound();
            }

            return View(new CarpoolLijstViewModel
            {
                WedstrijdId = wedstrijdId,
                Wedstrijden = wedstrijden,
                Carpools = await unitOfWork.Carpools.GetOverzichtAsync(wedstrijdId)
            });
        }

        [HttpGet]
        [Authorize(Roles = "Ouder,Zwemmer")]
        public async Task<IActionResult> Toevoegen(int? wedstrijdId)
        {
            var nu = DateTime.Now;
            var formulier = new CarpoolToevoegenViewModel
            {
                WedstrijdId = wedstrijdId,
                VertrekUur = new DateTime(nu.Year, nu.Month, nu.Day, nu.Hour, nu.Minute, 0).AddMinutes(1),
                Wedstrijden = await unitOfWork.Wedstrijden.GetPubliekOverzichtAsync()
            };
            return View(formulier);
        }

        [HttpPost]
        [Authorize(Roles = "Ouder,Zwemmer")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toevoegen(CarpoolToevoegenViewModel formulier)
        {
            string? chauffeurId = userManager.GetUserId(User);
            if (chauffeurId == null) return Unauthorized();

            formulier.Wedstrijden = await unitOfWork.Wedstrijden.GetPubliekOverzichtAsync();
            if (formulier.WedstrijdId != null && !formulier.Wedstrijden.Any(wedstrijd => wedstrijd.Id == formulier.WedstrijdId))
            {
                ModelState.AddModelError(nameof(formulier.WedstrijdId), "Kies een beschikbare wedstrijd.");
            }
            if (formulier.VertrekUur != null && formulier.VertrekUur <= DateTime.Now)
            {
                ModelState.AddModelError(nameof(formulier.VertrekUur), "Kies een vertrekmoment in de toekomst.");
            }

            if (!ModelState.IsValid) return View(formulier);

            unitOfWork.Carpools.Add(MapperProfile.NaarCarpool(formulier, chauffeurId));
            await unitOfWork.SaveChangesAsync();

            TempData["Melding"] = "Je carpool is aangemaakt.";
            return RedirectToAction(nameof(Index), new { wedstrijdId = formulier.WedstrijdId });
        }
    }
}

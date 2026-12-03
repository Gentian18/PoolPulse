namespace Zwemclub.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        // Bij meerdere rollen geldt de volgorde: Voorzitter, Trainer, Ouder, Zwemmer.
        public IActionResult Index()
        {
            if (User.IsInRole("Voorzitter"))
            {
                return RedirectToAction(nameof(Voorzitter));
            }

            if (User.IsInRole("Trainer"))
            {
                return RedirectToAction(nameof(Trainer));
            }

            if (User.IsInRole("Ouder"))
            {
                return RedirectToAction(nameof(Ouder));
            }

            if (User.IsInRole("Zwemmer"))
            {
                return RedirectToAction(nameof(Zwemmer));
            }

            return Forbid();
        }

        [Authorize(Roles = "Voorzitter")]
        public IActionResult Voorzitter() => View();

        [Authorize(Roles = "Trainer")]
        public IActionResult Trainer() => View();

        [Authorize(Roles = "Ouder")]
        public IActionResult Ouder() => View();

        // PLAK HIER DE BESTAANDE ZWEMMER-ACTIE UIT JE BRANCH (met het ophalen van de wedstrijden).
        [Authorize(Roles = "Zwemmer")]
        public IActionResult Zwemmer() => View();
    }
}
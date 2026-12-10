namespace Zwemclub.Controllers
{
    [Authorize]
    public class DashboardController(IUnitOfWork unitOfWork, UserManager<Gebruiker> userManager) : Controller
    {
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

        [Authorize(Roles = "Trainer,Voorzitter")]
        public IActionResult Trainer() => View();

        [Authorize(Roles = "Ouder,Voorzitter")]
        public IActionResult Ouder() => View();

        [Authorize(Roles = "Zwemmer,Voorzitter")]
        public async Task<IActionResult> Zwemmer()
        {
            string? zwemmerId = userManager.GetUserId(User);
            if (zwemmerId == null)
            {
                return Unauthorized();
            }

            return View(await unitOfWork.InschrijvingWedstrijden.GetVoorZwemmerAsync(zwemmerId));
        }
    }
}

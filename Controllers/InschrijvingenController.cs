using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [Authorize(Roles = "Zwemmer,Voorzitter")]
    public class InschrijvingenController(IUnitOfWork unitOfWork, UserManager<Gebruiker> userManager,
        IEmailService emailService, IMailSjabloonService mailSjabloonService,
        ILogger<InschrijvingenController> logger) : Controller
    {
        [HttpGet]
        [Authorize(Roles = "Voorzitter")]
        public async Task<IActionResult> Beheer(string? zwemmerId)
        {
            var zwemmers = (await userManager.GetUsersInRoleAsync("Zwemmer"))
                .Where(z => z.IsVerwijderd != true)
                .OrderBy(z => z.Naam).ThenBy(z => z.Voornaam).ToList();
            ViewBag.Zwemmers = zwemmers;
            if (string.IsNullOrEmpty(zwemmerId))
                return View(new List<ZwemmerInschrijvingViewModel>());

            var zwemmer = zwemmers.FirstOrDefault(z => z.Id == zwemmerId);
            if (zwemmer == null) return NotFound();
            ViewBag.ZwemmerId = zwemmer.Id;
            ViewBag.ZwemmerNaam = $"{zwemmer.Voornaam} {zwemmer.Naam}".Trim();
            return View(await unitOfWork.InschrijvingWedstrijden.GetVoorZwemmerAsync(zwemmer.Id));
        }

        [HttpGet]
        public async Task<IActionResult> Annuleren(int id, string? zwemmerId)
        {
            zwemmerId = BepaalZwemmerId(zwemmerId);
            if (zwemmerId == null) return NotFound();
            ViewBag.ZwemmerId = User.IsInRole("Voorzitter") ? zwemmerId : null;

            var inschrijving = await unitOfWork.InschrijvingWedstrijden.GetVoorAnnulerenAsync(id, zwemmerId);
            if (inschrijving == null) return NotFound();
            if (inschrijving.DatumAnnulatie != null || inschrijving.DatumDefinitief != null)
            {
                TempData["AnnuleringMelding"] = "Deze inschrijving kan niet meer worden geannuleerd.";
                return TerugNaarOverzicht(zwemmerId);
            }

            return View(MapperProfile.NaarAnnuleerInschrijving(inschrijving));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Annuleren(int id, AnnuleerInschrijvingViewModel model, string? zwemmerId)
        {
            zwemmerId = BepaalZwemmerId(zwemmerId);
            if (zwemmerId == null) return NotFound();
            ViewBag.ZwemmerId = User.IsInRole("Voorzitter") ? zwemmerId : null;

            var inschrijving = await unitOfWork.InschrijvingWedstrijden.GetVoorAnnulerenAsync(id, zwemmerId);
            if (inschrijving == null) return NotFound();
            if (inschrijving.DatumAnnulatie != null || inschrijving.DatumDefinitief != null)
            {
                TempData["AnnuleringMelding"] = "Deze inschrijving kan niet meer worden geannuleerd.";
                return TerugNaarOverzicht(zwemmerId);
            }

            if (!ModelState.IsValid)
            {
                var formulier = MapperProfile.NaarAnnuleerInschrijving(inschrijving);
                formulier.Reden = model.Reden;
                return View(formulier);
            }

            var geannuleerd = await unitOfWork.InschrijvingWedstrijden.AnnuleerAsync(id, zwemmerId, model.Reden.Trim(), DateTime.Now);
            if (!geannuleerd)
            {
                TempData["AnnuleringMelding"] = "Deze inschrijving kan niet meer worden geannuleerd.";
                return TerugNaarOverzicht(zwemmerId);
            }

            var mailsGelukt = await VerstuurAnnuleringAsync(inschrijving, zwemmerId, model.Reden.Trim());
            TempData["AnnuleringMelding"] = mailsGelukt
                ? "De inschrijving is geannuleerd."
                : "De inschrijving is geannuleerd, maar een of meerdere e-mails konden niet worden verstuurd.";
            return TerugNaarOverzicht(zwemmerId);
        }

        private string? BepaalZwemmerId(string? zwemmerId) => User.IsInRole("Voorzitter")
            ? (string.IsNullOrWhiteSpace(zwemmerId) ? null : zwemmerId)
            : userManager.GetUserId(User);

        private IActionResult TerugNaarOverzicht(string zwemmerId) => User.IsInRole("Voorzitter")
            ? RedirectToAction(nameof(Beheer), new { zwemmerId })
            : RedirectToAction("Zwemmer", "Dashboard");

        private async Task<bool> VerstuurAnnuleringAsync(InschrijvingWedstrijd inschrijving, string zwemmerId, string reden)
        {
            try
            {
                var zwemmer = await userManager.FindByIdAsync(zwemmerId);
                var adressen = await unitOfWork.InschrijvingWedstrijden.GetAnnuleringOntvangersAsync(zwemmerId, DateOnly.FromDateTime(DateTime.Today));
                var allesGelukt = adressen.Count > 0 && adressen.All(email => !string.IsNullOrWhiteSpace(email));
                var ontvangers = adressen.Where(email => !string.IsNullOrWhiteSpace(email))
                    .Select(email => email!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase);
                var (onderwerp, bericht) = await mailSjabloonService.MaakMailAsync(MailSjablonen.InschrijvingGeannuleerd,
                    new Dictionary<string, string>
                    {
                        ["Zwemmer"] = $"{zwemmer?.Voornaam} {zwemmer?.Naam}".Trim(),
                        ["Wedstrijd"] = inschrijving.WedstrijdReeks.Wedstrijd.Naam,
                        ["Reeks"] = inschrijving.WedstrijdReeks.ReeksType.Naam,
                        ["Datum"] = inschrijving.WedstrijdReeks.Wedstrijd.Datum.ToString("dd/MM/yyyy"),
                        ["Startuur"] = inschrijving.WedstrijdReeks.Startuur,
                        ["Reden"] = reden
                    });

                foreach (var ontvanger in ontvangers)
                {
                    try { await emailService.VerstuurAsync(ontvanger, onderwerp, bericht); }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Versturen van een annuleringsmail is mislukt.");
                        allesGelukt = false;
                    }
                }
                return allesGelukt;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ophalen van ontvangers voor een annulering is mislukt.");
                return false;
            }
        }
    }
}

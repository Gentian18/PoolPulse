using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [Authorize(Roles = "Zwemmer")]
    public class InschrijvingenController(IUnitOfWork unitOfWork, UserManager<Gebruiker> userManager,
        IEmailService emailService, IMailSjabloonService mailSjabloonService,
        ILogger<InschrijvingenController> logger) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Annuleren(int id)
        {
            var zwemmerId = userManager.GetUserId(User);
            if (zwemmerId == null) return Unauthorized();

            var inschrijving = await unitOfWork.InschrijvingWedstrijden.GetVoorAnnulerenAsync(id, zwemmerId);
            if (inschrijving == null) return NotFound();
            if (inschrijving.DatumAnnulatie != null || inschrijving.DatumDefinitief != null)
            {
                TempData["AnnuleringMelding"] = "Deze inschrijving kan niet meer worden geannuleerd.";
                return RedirectToAction("Zwemmer", "Dashboard");
            }

            return View(MapperProfile.NaarAnnuleerInschrijving(inschrijving));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Annuleren(int id, AnnuleerInschrijvingViewModel model)
        {
            var zwemmerId = userManager.GetUserId(User);
            if (zwemmerId == null) return Unauthorized();

            var inschrijving = await unitOfWork.InschrijvingWedstrijden.GetVoorAnnulerenAsync(id, zwemmerId);
            if (inschrijving == null) return NotFound();
            if (inschrijving.DatumAnnulatie != null || inschrijving.DatumDefinitief != null)
            {
                TempData["AnnuleringMelding"] = "Deze inschrijving kan niet meer worden geannuleerd.";
                return RedirectToAction("Zwemmer", "Dashboard");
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
                return RedirectToAction("Zwemmer", "Dashboard");
            }

            var mailsGelukt = await VerstuurAnnuleringAsync(inschrijving, zwemmerId, model.Reden.Trim());
            TempData["AnnuleringMelding"] = mailsGelukt
                ? "Je inschrijving is geannuleerd."
                : "Je inschrijving is geannuleerd, maar een of meerdere e-mails konden niet worden verstuurd.";
            return RedirectToAction("Zwemmer", "Dashboard");
        }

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

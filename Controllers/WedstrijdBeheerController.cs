using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [Authorize(Roles = "Voorzitter,Trainer")]
    public class WedstrijdBeheerController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly IMailSjabloonService _mailSjabloonService;
        private readonly UserManager<Gebruiker> _userManager;
        private readonly ILogger<WedstrijdBeheerController> _logger;
        private readonly ZwemclubContext _context;

        public WedstrijdBeheerController(
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            IMailSjabloonService mailSjabloonService,
            UserManager<Gebruiker> userManager,
            ILogger<WedstrijdBeheerController> logger,
            ZwemclubContext context)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _mailSjabloonService = mailSjabloonService;
            _userManager = userManager;
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index(string? zoekterm)
        {
            var wedstrijden = await _unitOfWork.Wedstrijden.GetAllAsync();
            var plaatsen = await _unitOfWork.Plaatsen.GetAllAsync();

            var plaatsenPerId = plaatsen.ToDictionary(plaats => plaats.Id);

            var overzicht = wedstrijden
                .Where(wedstrijd => !wedstrijd.IsVerwijderd)
                .Where(wedstrijd =>
                    string.IsNullOrWhiteSpace(zoekterm)
                    || wedstrijd.Naam.Contains(
                        zoekterm.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                .OrderBy(wedstrijd => wedstrijd.Datum)
                .Select(wedstrijd => MapperProfile.NaarBeheerOverzicht(wedstrijd, plaatsenPerId))
                .ToList();

            ViewData["Zoekterm"] = zoekterm;

            return View(overzicht);
        }

        public async Task<IActionResult> Details(int id)
        {
            var wedstrijd = await _unitOfWork.Wedstrijden.GetByIdAsync(id);

            if (wedstrijd == null)
            {
                return NotFound();
            }

            if (wedstrijd.IsVerwijderd)
            {
                return NotFound();
            }

            var plaats = await _unitOfWork.Plaatsen.GetByIdAsync(
                wedstrijd.PlaatsId
            );

            ViewData["Plaats"] = plaats;
            ViewData["Reeksen"] = await _context.WedstrijdReeksen.AsNoTracking()
                .Where(reeks => reeks.WedstrijdId == id && !reeks.IsVerwijderd)
                .OrderBy(reeks => reeks.Startuur).ThenBy(reeks => reeks.Id)
                .Select(MapperProfile.ReeksBeheerOverzicht)
                .ToListAsync();

            return View(wedstrijd);
        }

        [HttpGet]
        [Authorize(Roles = "Voorzitter")]
        public IActionResult Toevoegen()
        {
            var formulier = new WedstrijdToevoegenViewModel();

            return View(formulier);
        }

        [HttpPost]
        [Authorize(Roles = "Voorzitter")]
        public async Task<IActionResult> Toevoegen(
            WedstrijdToevoegenViewModel formulier)
        {
            if (!ModelState.IsValid)
            {
                return View(formulier);
            }

            if (formulier.Datum == null || formulier.DeadlineInschrijven == null)
            {
                return View(formulier);
            }

            var plaats = MapperProfile.NaarPlaats(formulier);

            var wedstrijd = MapperProfile.NaarWedstrijd(formulier, plaats);

            _unitOfWork.Wedstrijden.Add(wedstrijd);

            await _unitOfWork.SaveChangesAsync();

            var mailsGelukt = await MailTrainersAsync(wedstrijd, plaats);

            if (mailsGelukt)
            {
                TempData["Melding"] = "De wedstrijd is opgeslagen.";
            }
            else
            {
                TempData["Melding"] =
                    "De wedstrijd is opgeslagen, maar een of meerdere e-mails zijn mislukt.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> MailTrainersAsync(
            Wedstrijd wedstrijd,
            Plaats plaats)
        {
            var allesGelukt = true;

            try
            {
                var trainers = await _userManager.GetUsersInRoleAsync("Trainer");

                foreach (var trainer in trainers)
                {
                    if (!trainer.IsActief ||
                        trainer.IsVerwijderd == true ||
                        string.IsNullOrWhiteSpace(trainer.Email))
                    {
                        continue;
                    }

                    try
                    {
                        var (onderwerp, bericht) = await _mailSjabloonService.MaakMailAsync(
                            MailSjablonen.NieuweWedstrijd,
                            new Dictionary<string, string>
                            {
                                ["Voornaam"] = trainer.Voornaam ?? string.Empty,
                                ["Wedstrijd"] = wedstrijd.Naam,
                                ["Datum"] = wedstrijd.Datum.ToString("dd/MM/yyyy"),
                                ["Locatie"] = plaats.Naam + ", " + plaats.Gemeente,
                                ["Deadline"] = wedstrijd.DeadlineInschrijven.ToString("dd/MM/yyyy HH:mm")
                            });

                        await _emailService.VerstuurAsync(
                            trainer.Email,
                            onderwerp,
                            bericht
                        );
                    }
                    catch (Exception exception)
                    {
                        allesGelukt = false;

                        _logger.LogError(
                            exception,
                            "Een e-mail voor wedstrijd {WedstrijdId} is mislukt.",
                            wedstrijd.Id
                        );
                    }
                }
            }
            catch (Exception exception)
            {
                allesGelukt = false;

                _logger.LogError(
                    exception,
                    "De trainers voor wedstrijd {WedstrijdId} konden niet worden opgehaald.",
                    wedstrijd.Id
                );
            }

            return allesGelukt;
        }
    }
}

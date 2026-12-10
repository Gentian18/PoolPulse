using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [Authorize(Roles = "Trainer")]
    public class TrainerController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<Gebruiker> _userManager;

        public TrainerController(IUnitOfWork unitOfWork, UserManager<Gebruiker> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            Gebruiker? trainer = await _userManager.GetUserAsync(User);

            if (trainer == null)
            {
                return Unauthorized();
            }

            DateOnly vandaag = DateOnly.FromDateTime(DateTime.Today);

            IList<Gebruiker> zwemmers = await _userManager.GetUsersInRoleAsync("Zwemmer");

            List<TrainerGroep> koppelingen = await _unitOfWork.TrainerGroepen.GetAllAsync();

            List<Gebruiker> actieveZwemmers = zwemmers
                .Where(z =>
                z.IsActief && z.IsVerwijderd != true)
                .OrderBy(z => z.Naam)
                .ThenBy(z => z.Voornaam)
                .ToList();

            List<ZwemmerOverzichtViewModel> vm = [];

            foreach (Gebruiker zwemmer in actieveZwemmers)
            {
                bool zitInMijnGroep = koppelingen.Any(k =>
                k.TrainerId == trainer.Id &&
                k.ZwemmerId == zwemmer.Id &&
                k.DatumVanaf <= vandaag &&
k.DatumTot > vandaag);

                vm.Add(MapperProfile.NaarZwemmerOverzicht(zwemmer, zitInMijnGroep)
                );
            }

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            Gebruiker? trainer = await _userManager.GetUserAsync(User);

            if (trainer == null)
            {
                return Unauthorized();
            }

            Gebruiker? zwemmer = await _unitOfWork.GebruikerRepository.GetByIdAsync(id);

            if (zwemmer == null || zwemmer.IsVerwijderd == true)
            {
                return NotFound();
            }

            bool isZwemmer = await _userManager.IsInRoleAsync(zwemmer, "Zwemmer");

            if (!isZwemmer)
            {
                return NotFound();
            }

            DateOnly vandaag = DateOnly.FromDateTime(DateTime.Today);

            List<TrainerGroep> koppelingen = await _unitOfWork.TrainerGroepen.GetAllAsync();

            List<Gebruiker> gebruikers = await _unitOfWork.GebruikerRepository.GetAllAsync();

            List<TrainerGroep> zwemmerKoppelingen = koppelingen
                .Where(k => k.ZwemmerId == zwemmer.Id)
                .OrderByDescending(k =>
                k.DatumVanaf <= vandaag &
                k.DatumTot > vandaag)
                .ThenByDescending(k => k.DatumVanaf)
                .ThenByDescending(k => k.Id)
                .ToList();

            bool zitInMijnGroep = zwemmerKoppelingen.Any(k =>
                k.TrainerId == trainer.Id &&
                k.DatumVanaf <= vandaag &&
                k.DatumTot > vandaag);

            ZwemmerDetailsViewModel vm = MapperProfile.NaarZwemmerDetails(zwemmer, zitInMijnGroep);

            foreach (TrainerGroep koppeling in zwemmerKoppelingen)
            {
                Gebruiker? gekoppeldeTrainer = gebruikers.FirstOrDefault(g => g.Id == koppeling.TrainerId);

                bool isHuidigeKoppeling =
                    koppeling.DatumVanaf <= vandaag &&
                    koppeling.DatumTot >= vandaag &&
                    koppeling.DatumVanaf < koppeling.DatumTot;

                vm.Historiek.Add(
                    MapperProfile.NaarTrainerHistoriek(
                        koppeling,
                        gekoppeldeTrainer,
                        isHuidigeKoppeling)
                );
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToevoegenAanGroep(string id)
        {
            Gebruiker? trainer = await _userManager.GetUserAsync(User);

            if (trainer == null)
            {
                return Unauthorized();
            }

            Gebruiker? zwemmer = await _unitOfWork.GebruikerRepository.GetByIdAsync(id);

            if (zwemmer == null || zwemmer.IsVerwijderd == true)
            {
                return NotFound();
            }

            bool isZwemmer = await _userManager.IsInRoleAsync(zwemmer, "Zwemmer");

            if (!isZwemmer)
            {
                return NotFound();
            }

            if (!zwemmer.IsActief)
            {
                TempData["ErrorMessage"] = "Deze zwemmer is niet actief.";

                return RedirectToAction(nameof(Details), new { id });
            }

            DateOnly vandaag = DateOnly.FromDateTime(DateTime.Today);

            List<TrainerGroep> koppelingen = await _unitOfWork.TrainerGroepen.GetAllAsync();

            bool isAlGekoppeld = koppelingen.Any(k =>
                k.TrainerId == trainer.Id &&
                k.ZwemmerId == zwemmer.Id &&
                k.DatumTot > vandaag);

            if (isAlGekoppeld)
            {
                TempData["ErrorMessage"] = "Er bestaat al een huidige of toekomstige koppeling.";

                return RedirectToAction(nameof(Details), new { id });
            }

            TrainerGroep nieuweKoppeling = new TrainerGroep
            {
                TrainerId = trainer.Id,
                ZwemmerId = zwemmer.Id,
                DatumVanaf = vandaag,
                DatumTot = DateOnly.MaxValue
            };

            _unitOfWork.TrainerGroepen.Add(nieuweKoppeling);

            await _unitOfWork.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{zwemmer.Voornaam} is succesvol toegevoegd aan je groep.";

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerwijderenUitGroep(string id)
        {
            Gebruiker? trainer = await _userManager.GetUserAsync(User);

            if (trainer == null)
            {
                return Unauthorized();
            }

            Gebruiker? zwemmer = await _unitOfWork.GebruikerRepository.GetByIdAsync(id);

            if (zwemmer == null || zwemmer.IsVerwijderd == true)
            {
                return NotFound();
            }

            DateOnly vandaag = DateOnly.FromDateTime(DateTime.Today);

            List<TrainerGroep> koppelingen = await _unitOfWork.TrainerGroepen.GetAllAsync();

            List<TrainerGroep> actieveKoppelingen =
                koppelingen.Where(k =>
                    k.TrainerId == trainer.Id &&
                    k.ZwemmerId == zwemmer.Id &&
                    k.DatumVanaf <= vandaag &&
                    k.DatumTot > vandaag)
                .ToList();

            if (!actieveKoppelingen.Any())
            {
                TempData["ErrorMessage"] = "Deze zwemmer behoort niet tot jouw groep.";

                return RedirectToAction(nameof(Details), new { id });
            }

            foreach (TrainerGroep koppeling in actieveKoppelingen)
            {
                koppeling.DatumTot = vandaag;

                _unitOfWork.TrainerGroepen.Update(koppeling);
            }

            await _unitOfWork.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{zwemmer.Voornaam} is succesvol verwijderd uit je groep.";

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InactiefZetten(string id)
        {
            Gebruiker? trainer = await _userManager.GetUserAsync(User);

            if (trainer == null)
            {
                return Unauthorized();
            }

            Gebruiker? zwemmer = await _unitOfWork.GebruikerRepository.GetByIdAsync(id);

            if (zwemmer == null ||
                zwemmer.IsVerwijderd == true)
            {
                return NotFound();
            }

            bool isZwemmer =
                await _userManager.IsInRoleAsync(zwemmer, "Zwemmer");

            if (!isZwemmer)
            {
                return NotFound();
            }

            DateOnly vandaag = DateOnly.FromDateTime(DateTime.Today);

            List<TrainerGroep> koppelingen = await _unitOfWork.TrainerGroepen.GetAllAsync();

            bool zitInMijnGroep = koppelingen.Any(k =>
                k.TrainerId == trainer.Id &&
                k.ZwemmerId == zwemmer.Id &&
                k.DatumVanaf <= vandaag &&
                k.DatumTot > vandaag);

            if (!zitInMijnGroep)
            {
                return Forbid();
            }

            zwemmer.IsActief = false;

            IdentityResult resultaat = await _userManager.UpdateSecurityStampAsync(zwemmer);

            if (!resultaat.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "De zwemmer kon niet inactief gezet worden.";

                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["SuccessMessage"] = $"{zwemmer.Voornaam} is succesvol inactief gezet.";

            return RedirectToAction(nameof(Details), new { id });
        }

    }
}

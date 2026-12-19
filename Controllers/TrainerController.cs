using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [Authorize(Roles = "Trainer,Voorzitter")]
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
        public async Task<IActionResult> Index(string? trainerId)
        {
            if (!User.IsInRole("Voorzitter") && !string.IsNullOrEmpty(trainerId) && trainerId != _userManager.GetUserId(User)) return Forbid();
            if (User.IsInRole("Voorzitter"))
            {
                var trainers = (await _userManager.GetUsersInRoleAsync("Trainer"))
                    .Where(t => t.IsActief && t.IsVerwijderd != true).OrderBy(t => t.Naam).ThenBy(t => t.Voornaam).ToList();
                ViewBag.Trainers = trainers;
                if (string.IsNullOrEmpty(trainerId)) return View(new List<ZwemmerOverzichtViewModel>());
            }
            Gebruiker? trainer = await BepaalTrainerAsync(trainerId);

            if (trainer == null)
            {
                return NotFound();
            }

            ViewBag.TrainerId = trainer.Id;
            ViewBag.TrainerNaam = $"{trainer.Voornaam} {trainer.Naam}".Trim();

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
        public async Task<IActionResult> Details(string id, string? trainerId)
        {
            if (!User.IsInRole("Voorzitter") && !string.IsNullOrEmpty(trainerId) && trainerId != _userManager.GetUserId(User)) return Forbid();
            Gebruiker? trainer = await BepaalTrainerAsync(trainerId);

            if (trainer == null)
            {
                return NotFound();
            }
            ViewBag.TrainerId = trainer.Id;
            ViewBag.TrainerNaam = $"{trainer.Voornaam} {trainer.Naam}".Trim();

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

            if (!zitInMijnGroep && !User.IsInRole("Voorzitter"))
            {
                return Forbid();
            }

            ZwemmerDetailsViewModel vm = MapperProfile.NaarZwemmerDetails(zwemmer, zitInMijnGroep);

            foreach (TrainerGroep koppeling in zwemmerKoppelingen)
            {
                Gebruiker? gekoppeldeTrainer = gebruikers.FirstOrDefault(g => g.Id == koppeling.TrainerId);

                bool isHuidigeKoppeling =
                    koppeling.DatumVanaf <= vandaag &&
                    koppeling.DatumTot > vandaag;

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
        public async Task<IActionResult> ToevoegenAanGroep(string id, string? trainerId)
        {
            if (!User.IsInRole("Voorzitter") && !string.IsNullOrEmpty(trainerId) && trainerId != _userManager.GetUserId(User)) return Forbid();
            Gebruiker? trainer = await BepaalTrainerAsync(trainerId);

            if (trainer == null)
            {
                return NotFound();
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

                return RedirectToAction(nameof(Index), new { trainerId = trainer.Id });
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

                return RedirectToAction(nameof(Index), new { trainerId = trainer.Id });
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

            return RedirectToAction(nameof(Details), new { id, trainerId = trainer.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerwijderenUitGroep(string id, string? trainerId)
        {
            if (!User.IsInRole("Voorzitter") && !string.IsNullOrEmpty(trainerId) && trainerId != _userManager.GetUserId(User)) return Forbid();
            Gebruiker? trainer = await BepaalTrainerAsync(trainerId);

            if (trainer == null)
            {
                return NotFound();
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
                return Forbid();
            }

            foreach (TrainerGroep koppeling in actieveKoppelingen)
            {
                koppeling.DatumTot = vandaag;

                _unitOfWork.TrainerGroepen.Update(koppeling);
            }

            await _unitOfWork.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{zwemmer.Voornaam} is succesvol verwijderd uit je groep.";

            return RedirectToAction(nameof(Index), new { trainerId = trainer.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InactiefZetten(string id, string? trainerId)
        {
            if (!User.IsInRole("Voorzitter") && !string.IsNullOrEmpty(trainerId) && trainerId != _userManager.GetUserId(User)) return Forbid();
            Gebruiker? trainer = await BepaalTrainerAsync(trainerId);

            if (trainer == null)
            {
                return NotFound();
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

            if (!zitInMijnGroep && !User.IsInRole("Voorzitter"))
            {
                return Forbid();
            }

            zwemmer.IsActief = false;

            IdentityResult resultaat = await _userManager.UpdateSecurityStampAsync(zwemmer);

            if (!resultaat.Succeeded)
            {
                TempData["ErrorMessage"] =
                    "De zwemmer kon niet inactief gezet worden.";

                return RedirectToAction(nameof(Details), new { id, trainerId = trainer.Id });
            }

            TempData["SuccessMessage"] = $"{zwemmer.Voornaam} is succesvol inactief gezet.";

            return RedirectToAction(nameof(Details), new { id, trainerId = trainer.Id });
        }

        private async Task<Gebruiker?> BepaalTrainerAsync(string? trainerId)
        {
            var id = User.IsInRole("Voorzitter") ? trainerId : _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(id)) return null;
            var trainer = await _userManager.FindByIdAsync(id);
            return trainer != null && trainer.IsActief && trainer.IsVerwijderd != true &&
                   await _userManager.IsInRoleAsync(trainer, "Trainer") ? trainer : null;
        }

    }
}

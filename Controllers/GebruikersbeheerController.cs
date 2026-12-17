using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Voorzitter")]
public class GebruikersbeheerController(UserManager<Gebruiker> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var gebruikers = await userManager.Users.AsNoTracking()
            .Where(g => g.IsActief && g.IsVerwijderd != true)
            .OrderBy(g => g.Naam).ThenBy(g => g.Voornaam).ToListAsync();
        var trainers = (await userManager.GetUsersInRoleAsync("Trainer"))
            .Select(g => g.Id).ToHashSet();
        return View(gebruikers.Select(g => new GebruikersbeheerViewModel
        {
            Id = g.Id,
            Naam = $"{g.Voornaam} {g.Naam}".Trim(),
            Email = g.Email ?? string.Empty,
            IsTrainer = trainers.Contains(g.Id)
        }).ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TrainerToekennen(string id)
    {
        var gebruiker = await userManager.FindByIdAsync(id);
        if (gebruiker == null || !gebruiker.IsActief || gebruiker.IsVerwijderd == true)
            return NotFound();
        if (await userManager.IsInRoleAsync(gebruiker, "Trainer"))
        {
            TempData["Melding"] = "Deze gebruiker is al trainer.";
            return RedirectToAction(nameof(Index));
        }
        var resultaat = await userManager.AddToRoleAsync(gebruiker, "Trainer");
        TempData[resultaat.Succeeded ? "Melding" : "Fout"] = resultaat.Succeeded
            ? "De trainerrol is toegekend. De gebruiker ziet de rol na opnieuw aanmelden."
            : "De trainerrol kon niet worden toegekend.";
        return RedirectToAction(nameof(Index));
    }
}

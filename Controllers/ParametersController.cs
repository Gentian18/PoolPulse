using System.Data;
using System.Data.Common;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Voorzitter")]
public class ParametersController(ZwemclubContext context, ILogger<ParametersController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var parameters = await context.Parameters.AsNoTracking()
            .Where(p => p.Naam == "Clubnaam" || p.Naam == "ContactEmail" || p.Naam == "ContactTelefoon" || p.Naam == "ContactLocatie")
            .ToListAsync();
        var parameter = parameters.FirstOrDefault(p => p.Naam == "Clubnaam");
        if (parameter == null)
        {
            ViewData["ParameterOntbreekt"] = true;
            return View(new ParametersViewModel());
        }

        return View(new ParametersViewModel
        {
            Clubnaam = parameter.Waarde,
            ContactEmail = await ClubContactEmail.BepaalAsync(context, parameters.FirstOrDefault(p => p.Naam == "ContactEmail")?.Waarde),
            Telefoonnummer = parameters.FirstOrDefault(p => p.Naam == "ContactTelefoon")?.Waarde,
            Locatie = parameters.FirstOrDefault(p => p.Naam == "ContactLocatie")?.Waarde
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ParametersViewModel model)
    {
        model.Clubnaam = model.Clubnaam?.Trim() ?? string.Empty;
        model.ContactEmail = model.ContactEmail?.Trim();
        model.Telefoonnummer = model.Telefoonnummer?.Trim();
        model.Locatie = model.Locatie?.Trim();
        if (string.IsNullOrWhiteSpace(model.Clubnaam))
            ModelState.AddModelError(nameof(model.Clubnaam), "Vul de clubnaam in.");
        else if (model.Clubnaam.Any(char.IsControl))
            ModelState.AddModelError(nameof(model.Clubnaam), "De clubnaam mag geen controle- of regeleindetekens bevatten.");
        if (model.Clubnaam.Length > 256)
            ModelState.AddModelError(nameof(model.Clubnaam), "De clubnaam mag maximaal 256 tekens bevatten.");

        if (!string.IsNullOrEmpty(model.ContactEmail) &&
            (model.ContactEmail.Length > 256 || model.ContactEmail.Any(char.IsControl) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(model.ContactEmail)))
            ModelState.AddModelError(nameof(model.ContactEmail), "Vul een geldig e-mailadres van maximaal 256 tekens in.");
        if (!string.IsNullOrEmpty(model.Telefoonnummer) &&
            (model.Telefoonnummer.Length > 50 || model.Telefoonnummer.Any(char.IsControl) || !new System.ComponentModel.DataAnnotations.PhoneAttribute().IsValid(model.Telefoonnummer)))
            ModelState.AddModelError(nameof(model.Telefoonnummer), "Vul een geldig telefoonnummer van maximaal 50 tekens in.");
        if (!string.IsNullOrEmpty(model.Locatie) && (model.Locatie.Length > 256 || model.Locatie.Any(char.IsControl)))
            ModelState.AddModelError(nameof(model.Locatie), "Vul een locatie van maximaal 256 tekens zonder regeleinden in.");

        if (!ModelState.IsValid) return View(model);

        try
        {
            await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var parameters = await context.Parameters.Where(p => p.Naam == "Clubnaam" || p.Naam == "ContactEmail" ||
                p.Naam == "ContactTelefoon" || p.Naam == "ContactLocatie").ToListAsync();
            var parameter = parameters.FirstOrDefault(p => p.Naam == "Clubnaam");
            if (parameter == null)
            {
                ViewData["ParameterOntbreekt"] = true;
                return View(model);
            }
            parameter.Waarde = model.Clubnaam;
            foreach (var (naam, waarde) in new[]
            {
                ("ContactEmail", model.ContactEmail), ("ContactTelefoon", model.Telefoonnummer), ("ContactLocatie", model.Locatie)
            })
            {
                var bestaande = parameters.FirstOrDefault(p => p.Naam == naam);
                if (bestaande != null) bestaande.Waarde = waarde ?? string.Empty;
                else if (naam == "ContactEmail" || !string.IsNullOrEmpty(waarde))
                    context.Parameters.Add(new Parameter { Naam = naam, Waarde = waarde ?? string.Empty });
            }
            await context.SaveChangesAsync();
            await transactie.CommitAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Opslaan van de clubgegevens is mislukt.");
            ModelState.AddModelError(string.Empty, "De instellingen konden niet worden opgeslagen. Probeer opnieuw.");
            return View(model);
        }

        TempData["ParametersMelding"] = "De instellingen zijn opgeslagen.";
        return RedirectToAction(nameof(Index));
    }
}

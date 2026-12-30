using System.Data;
using System.Data.Common;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Ouder")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class KindContactController(ZwemclubContext context, UserManager<Gebruiker> userManager, ILogger<KindContactController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Aanpassen(string id)
    {
        var ouderId = userManager.GetUserId(User);
        if (ouderId == null) return Unauthorized();
        var kind = await ZoekGekoppeldKindAsync(ouderId, id);
        if (kind == null) return NotFound();
        return View(new KindContactViewModel
        {
            Naam = NaamVan(kind), Email = kind.Email, Telefoonnummer = kind.PhoneNumber,
            ConcurrencyStamp = kind.ConcurrencyStamp
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aanpassen(string id, KindContactViewModel model)
    {
        var ouderId = userManager.GetUserId(User);
        if (ouderId == null) return Unauthorized();

        try
        {
            // Controleer de koppeling en dubbele adressen binnen dezelfde transactie als de wijziging.
            await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var kind = await ZoekGekoppeldKindAsync(ouderId, id);
            if (kind == null) return NotFound();
            model.Naam = NaamVan(kind);
            model.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
            model.Telefoonnummer = string.IsNullOrWhiteSpace(model.Telefoonnummer) ? null : model.Telefoonnummer.Trim();

            if (string.IsNullOrEmpty(model.ConcurrencyStamp) || model.ConcurrencyStamp != kind.ConcurrencyStamp)
                ModelState.AddModelError(string.Empty, "De gegevens zijn intussen gewijzigd. Open deze pagina opnieuw en controleer ze.");
            if (model.Email != null && (model.Email.Length > 256 || model.Email.Any(char.IsControl) || !new EmailAddressAttribute().IsValid(model.Email)))
                ModelState.AddModelError(nameof(model.Email), "Vul een geldig e-mailadres in van maximaal 256 tekens.");
            if (model.Telefoonnummer != null && (model.Telefoonnummer.Length > 50 || model.Telefoonnummer.Any(char.IsControl) || !new PhoneAttribute().IsValid(model.Telefoonnummer)))
                ModelState.AddModelError(nameof(model.Telefoonnummer), "Vul een geldig gsm-nummer in van maximaal 50 tekens.");
            if (model.Email == null && !string.IsNullOrWhiteSpace(kind.Email) && await userManager.HasPasswordAsync(kind))
                ModelState.AddModelError(nameof(model.Email), "Dit kind heeft een account met wachtwoord. Vul een e-mailadres in om aanmelden mogelijk te houden.");

            if (ModelState.IsValid && model.Email != null)
            {
                var genormaliseerd = userManager.NormalizeEmail(model.Email);
                if (await context.Users.AnyAsync(g => g.Id != kind.Id && g.NormalizedEmail == genormaliseerd))
                    ModelState.AddModelError(nameof(model.Email), "Dit e-mailadres is al in gebruik.");
            }
            if (!ModelState.IsValid) return View(model);

            var emailGewijzigd = !string.Equals(kind.Email, model.Email, StringComparison.Ordinal);
            kind.PhoneNumber = model.Telefoonnummer;
            // SetEmailAsync past ook de genormaliseerde e-mail, bevestiging en security stamp aan.
            var resultaat = emailGewijzigd
                ? await userManager.SetEmailAsync(kind, model.Email)
                : await userManager.UpdateAsync(kind);
            if (!resultaat.Succeeded)
            {
                foreach (var fout in resultaat.Errors)
                    ModelState.AddModelError(string.Empty, fout.Code == "ConcurrencyFailure"
                        ? "De gegevens zijn intussen gewijzigd. Open deze pagina opnieuw en probeer het opnieuw."
                        : "De gegevens konden niet worden opgeslagen. Controleer de invoer en probeer opnieuw.");
                return View(model);
            }

            await transactie.CommitAsync();
            TempData["KindContactMelding"] = "De contactgegevens zijn opgeslagen.";
            return RedirectToAction("Details", "Kinderen", new { id });
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Contactgegevens van een gekoppeld kind konden niet worden opgeslagen.");
            ModelState.AddModelError(string.Empty, "De gegevens konden niet worden opgeslagen. Probeer opnieuw.");
            return View(model);
        }
    }

    private async Task<Gebruiker?> ZoekGekoppeldKindAsync(string ouderId, string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return await context.Users.SingleOrDefaultAsync(g => g.Id == id && g.IsVerwijderd != true &&
            context.VoogdZwemmers.Any(k => k.VoogdId == ouderId && k.ZwemmerId == g.Id));
    }

    private static string NaamVan(Gebruiker kind) => $"{kind.Voornaam} {kind.Naam}".Trim();
}

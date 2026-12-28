using System.Data;
using System.Data.Common;
using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Voorzitter")]
public class GebruikersbeheerController(
    ZwemclubContext context,
    UserManager<Gebruiker> userManager,
    ILogger<GebruikersbeheerController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? zoekterm, string? rol)
    {
        var beschikbareRollen = await context.Roles.AsNoTracking().Where(r => r.Name != null)
            .OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();
        zoekterm = zoekterm?.Trim();
        if (!string.IsNullOrEmpty(rol) && !beschikbareRollen.Contains(rol)) return BadRequest();

        var query = context.Users.AsNoTracking().Where(g => g.IsVerwijderd != true);
        if (!string.IsNullOrEmpty(zoekterm))
        {
            query = query.Where(g => ((g.Voornaam ?? "") + " " + (g.Naam ?? "")).Contains(zoekterm) ||
                ((g.Naam ?? "") + " " + (g.Voornaam ?? "")).Contains(zoekterm));
        }
        if (!string.IsNullOrEmpty(rol))
        {
            query = query.Where(g => context.UserRoles.Any(ur => ur.UserId == g.Id &&
                context.Roles.Any(r => r.Id == ur.RoleId && r.Name == rol)));
        }

        var gebruikers = await query.OrderBy(g => g.Naam).ThenBy(g => g.Voornaam).ToListAsync();
        var ids = gebruikers.Select(g => g.Id).ToList();
        var rollen = await (from gebruikerRol in context.UserRoles
                            join gebruikersRol in context.Roles on gebruikerRol.RoleId equals gebruikersRol.Id
                            where ids.Contains(gebruikerRol.UserId) && gebruikersRol.Name != null
                            select new { gebruikerRol.UserId, Rol = gebruikersRol.Name! }).ToListAsync();

        return View(new GebruikersbeheerOverzichtViewModel
        {
            Zoekterm = zoekterm,
            Rol = rol,
            BeschikbareRollen = beschikbareRollen,
            Gebruikers = gebruikers.Select(g => MapperProfile.NaarGebruikersbeheerRegel(g,
                rollen.Where(r => r.UserId == g.Id).Select(r => r.Rol).ToList())).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id, string? zoekterm, string? filterRol)
    {
        var gebruiker = await context.Users.AsNoTracking().Include(g => g.Geslacht)
            .SingleOrDefaultAsync(g => g.Id == id && g.IsVerwijderd != true);
        if (gebruiker == null) return NotFound();
        var model = MapperProfile.NaarGebruikersbeheerDetails(gebruiker, await userManager.GetRolesAsync(gebruiker));
        model.BeschikbareRollen = await context.Roles.AsNoTracking().Where(r => r.Name != null)
            .OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();
        model.Zoekterm = zoekterm;
        model.FilterRol = filterRol;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FederatieNummerOpslaan(FederatieNummerViewModel model)
    {
        IActionResult Terug(string melding, bool fout)
        {
            TempData["GebruikersbeheerMelding"] = melding;
            TempData["GebruikersbeheerFout"] = fout;
            return RedirectToAction(nameof(Details), new { id = model.Id, model.Zoekterm, model.FilterRol });
        }

        var nummer = model.FederatieNummer?.Trim();
        if (string.IsNullOrEmpty(nummer) || nummer.Length > 256)
            return Terug("Vul een federatienummer van maximaal 256 tekens in.", true);

        try
        {
            // Ook gelijktijdige toekenningen moeten de controle en het opslaan samen uitvoeren.
            await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var gebruiker = await userManager.FindByIdAsync(model.Id);
            if (gebruiker == null || gebruiker.IsVerwijderd == true || !await userManager.IsInRoleAsync(gebruiker, "Zwemmer"))
                return NotFound();
            if (string.IsNullOrEmpty(model.ConcurrencyStamp) || gebruiker.ConcurrencyStamp != model.ConcurrencyStamp)
                return Terug("De gebruiker is intussen gewijzigd. Controleer het federatienummer opnieuw.", true);

            var genormaliseerd = nummer.ToUpperInvariant();
            if (await context.Users.AnyAsync(g => g.Id != gebruiker.Id && g.FederatieNummer != null &&
                g.FederatieNummer.Trim().ToUpper() == genormaliseerd))
                return Terug("Dit federatienummer is al aan een andere gebruiker toegekend.", true);

            gebruiker.FederatieNummer = nummer;
            var resultaat = await userManager.UpdateAsync(gebruiker);
            if (!resultaat.Succeeded)
                return Terug("Het federatienummer kon niet worden opgeslagen. Probeer opnieuw.", true);
            await transactie.CommitAsync();
            return Terug("Het federatienummer is opgeslagen.", false);
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Federatienummer voor gebruiker {GebruikerId} kon niet worden opgeslagen.", model.Id);
            return Terug("Het federatienummer kon niet worden opgeslagen. Probeer opnieuw.", true);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RollenOpslaan(GebruikersbeheerRollenViewModel model)
    {
        var gebruikerId = userManager.GetUserId(User);
        if (gebruikerId == null) return Unauthorized();
        try
        {
            await using var transactie = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var gebruiker = await userManager.FindByIdAsync(model.Id);
            if (gebruiker == null || gebruiker.IsVerwijderd == true) return NotFound();
            if (string.IsNullOrEmpty(model.ConcurrencyStamp) || gebruiker.ConcurrencyStamp != model.ConcurrencyStamp)
                return NaarDetails(model, "De gebruiker is intussen gewijzigd. Controleer de rollen opnieuw.", true);

            var beschikbareRollen = await context.Roles.Where(r => r.Name != null).Select(r => r.Name!).ToListAsync();
            var gekozenRollen = (model.Rollen ?? []).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (gekozenRollen.Count == 0 || gekozenRollen.Any(r => !beschikbareRollen.Contains(r)))
                return NaarDetails(model, "Kies minstens één geldige rol.", true);

            var huidigeRollen = await userManager.GetRolesAsync(gebruiker);
            var teVerwijderen = huidigeRollen.Except(gekozenRollen, StringComparer.OrdinalIgnoreCase).ToArray();
            var toeTeVoegen = gekozenRollen.Except(huidigeRollen, StringComparer.OrdinalIgnoreCase).ToArray();
            if (teVerwijderen.Contains("Voorzitter", StringComparer.OrdinalIgnoreCase))
            {
                var aantalVoorzitters = await (from gebruikersRol in context.UserRoles
                    join rol in context.Roles on gebruikersRol.RoleId equals rol.Id
                    join voorzitter in context.Users on gebruikersRol.UserId equals voorzitter.Id
                    where rol.NormalizedName == "VOORZITTER" && voorzitter.IsActief && voorzitter.IsVerwijderd != true
                    select voorzitter.Id).CountAsync();
                if (gebruiker.Id == gebruikerId || (gebruiker.IsActief && aantalVoorzitters <= 1))
                    return NaarDetails(model, "Je kunt je eigen voorzittersrol en de laatste actieve voorzitter niet verwijderen.", true);
            }

            if (teVerwijderen.Length == 0 && toeTeVoegen.Length == 0)
                return NaarDetails(model, "De rollen zijn ongewijzigd.", false);

            var verwijderd = await userManager.RemoveFromRolesAsync(gebruiker, teVerwijderen);
            if (!verwijderd.Succeeded) return NaarDetails(model, "De rollen konden niet worden opgeslagen. Probeer opnieuw.", true);
            var toegevoegd = await userManager.AddToRolesAsync(gebruiker, toeTeVoegen);
            if (!toegevoegd.Succeeded) return NaarDetails(model, "De rollen konden niet worden opgeslagen. Probeer opnieuw.", true);
            var sessie = await userManager.UpdateSecurityStampAsync(gebruiker);
            if (!sessie.Succeeded) return NaarDetails(model, "De rollen konden niet worden opgeslagen. Probeer opnieuw.", true);
            await transactie.CommitAsync();
            return NaarDetails(model, "De rollen zijn opgeslagen. De gebruiker moet opnieuw aanmelden.", false);
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException or InvalidOperationException { InnerException: DbException })
        {
            logger.LogWarning(ex, "Rollen voor gebruiker {GebruikerId} konden niet worden opgeslagen.", model.Id);
            return NaarDetails(model, "De rollen konden niet worden opgeslagen. Probeer opnieuw.", true);
        }
    }

    private IActionResult NaarDetails(GebruikersbeheerRollenViewModel model, string melding, bool fout)
    {
        TempData["GebruikersbeheerMelding"] = melding;
        TempData["GebruikersbeheerFout"] = fout;
        return RedirectToAction(nameof(Details), new { id = model.Id, model.Zoekterm, model.FilterRol });
    }
}

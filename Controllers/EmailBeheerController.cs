using Zwemclub.Configuration;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers;

[Authorize(Roles = "Voorzitter")]
public class EmailBeheerController(IUnitOfWork unitOfWork) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var mails = await unitOfWork.Mails.GetAllAsync();
        var sjablonen = MailSjablonen.Alle
            .Select(definitie => (Definitie: definitie, Mail: mails.FirstOrDefault(mail => mail.Id == definitie.Id && !mail.IsVerwijderd)))
            .Where(sjabloon => sjabloon.Mail != null)
            .Select(sjabloon => MapperProfile.NaarEmailSjabloonOverzicht(sjabloon.Mail!, sjabloon.Definitie))
            .ToList();
        return View(sjablonen);
    }

    [HttpGet]
    public async Task<IActionResult> Aanpassen(int id)
    {
        var (mail, definitie) = await ZoekSjabloonAsync(id);
        if (mail == null || definitie == null) return NotFound();
        return View(MapperProfile.NaarEmailSjabloonFormulier(mail, definitie));
    }

    [HttpPost]
    public async Task<IActionResult> Aanpassen(int id, EmailSjabloonFormulierViewModel model)
    {
        var (mail, definitie) = await ZoekSjabloonAsync(id);
        if (mail == null || definitie == null) return NotFound();

        var ontbrekend = MailSjablonen.OntbrekendeVelden(definitie, model.Onderwerp ?? string.Empty, model.Body ?? string.Empty);
        if (ontbrekend.Count > 0)
            ModelState.AddModelError(string.Empty,
                "Deze verplichte velden ontbreken in het sjabloon: " + string.Join(", ", ontbrekend.Select(MailSjablonen.Veld)) + ".");

        var onbekend = MailSjablonen.OnbekendeVelden(definitie, model.Onderwerp ?? string.Empty, model.Body ?? string.Empty);
        if (onbekend.Count > 0)
            ModelState.AddModelError(string.Empty,
                "Deze velden bestaan niet voor dit sjabloon: " + string.Join(", ", onbekend.Select(MailSjablonen.Veld)) + ".");

        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model.MetDefinitie(mail, definitie));
        }

        MapperProfile.WerkEmailSjabloonBij(model, mail);
        await unitOfWork.SaveChangesAsync();
        TempData["EmailMelding"] = $"Het sjabloon \"{mail.Naam}\" is opgeslagen.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<(Mail? Mail, MailSjabloonDefinitie? Definitie)> ZoekSjabloonAsync(int id)
    {
        var definitie = MailSjablonen.Zoek(id);
        if (definitie == null) return (null, null);
        var mail = await unitOfWork.Mails.GetByIdAsync(id);
        return mail == null || mail.IsVerwijderd ? (null, null) : (mail, definitie);
    }
}

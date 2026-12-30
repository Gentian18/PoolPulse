using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [AllowAnonymous]
    public class ContactController(ZwemclubContext context) : Controller
    {
        public async Task<IActionResult> IndexAsync()
        {
            var parameters = await context.Parameters.AsNoTracking().Where(p =>
                p.Naam == "Clubnaam" || p.Naam == "ContactEmail" || p.Naam == "ContactTelefoon" || p.Naam == "ContactLocatie").ToListAsync();
            return View(new ContactViewModel
            {
                Clubnaam = parameters.FirstOrDefault(p => p.Naam == "Clubnaam")?.Waarde ?? "Zwemclub",
                Email = await ClubContactEmail.BepaalAsync(context, parameters.FirstOrDefault(p => p.Naam == "ContactEmail")?.Waarde),
                Telefoonnummer = parameters.FirstOrDefault(p => p.Naam == "ContactTelefoon")?.Waarde,
                Locatie = parameters.FirstOrDefault(p => p.Naam == "ContactLocatie")?.Waarde
            });
        }
    }
}

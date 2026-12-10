using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Zwemclub.ViewModels;

namespace Zwemclub.Controllers
{
    [AllowAnonymous]
    public class WachtwoordController : Controller
    {
        private readonly UserManager<Gebruiker> _userManager;
        private readonly IEmailService _emailService;
        private readonly IMailSjabloonService _mailSjabloonService;
        private readonly IConfiguration _configuratie;
        private readonly ILogger<WachtwoordController> _logger;

        public WachtwoordController(UserManager<Gebruiker> userManager, IEmailService emailService,
            IMailSjabloonService mailSjabloonService, IConfiguration configuratie, ILogger<WachtwoordController> logger)
        {
            _userManager = userManager;
            _emailService = emailService;
            _mailSjabloonService = mailSjabloonService;
            _configuratie = configuratie;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Vergeten() => View(new WachtwoordVergetenViewModel());

        [HttpPost]
        public async Task<IActionResult> Vergeten(WachtwoordVergetenViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var gebruiker = await _userManager.FindByEmailAsync(model.Email);
            if (gebruiker != null && gebruiker.IsActief && gebruiker.IsVerwijderd != true)
            {
                try
                {
                    var publiekeUrl = _configuratie["PubliekeUrl"];
                    if (!Uri.TryCreate(publiekeUrl, UriKind.Absolute, out var basisUrl) ||
                        basisUrl.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(basisUrl.Query) ||
                        !string.IsNullOrEmpty(basisUrl.Fragment))
                        throw new InvalidOperationException("PubliekeUrl moet een geldig HTTPS-adres zijn.");

                    var token = await _userManager.GeneratePasswordResetTokenAsync(gebruiker);
                    var gecodeerdToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                    var pad = Url.Action(nameof(Reset), "Wachtwoord", new { gebruikerId = gebruiker.Id, token = gecodeerdToken })
                        ?? throw new InvalidOperationException("De resetlink kon niet worden opgebouwd.");
                    var resetLink = new Uri(basisUrl, pad).AbsoluteUri;
                    var (onderwerp, bericht) = await _mailSjabloonService.MaakMailAsync(MailSjablonen.WachtwoordReset,
                        new Dictionary<string, string> { ["ResetLink"] = resetLink });
                    await _emailService.VerstuurAsync(gebruiker.Email!, onderwerp, bericht);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Versturen van een wachtwoordreset is mislukt.");
                }
            }
            return RedirectToAction(nameof(AanvraagBevestigd));
        }

        [HttpGet]
        public IActionResult AanvraagBevestigd() => View();

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Reset(string? gebruikerId, string? token)
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";
            if (string.IsNullOrWhiteSpace(gebruikerId) || string.IsNullOrWhiteSpace(token))
                return View("OngeldigeLink");
            return View(new WachtwoordResetViewModel { GebruikerId = gebruikerId, Token = token });
        }

        [HttpPost]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Reset(WachtwoordResetViewModel model)
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";
            if (string.IsNullOrWhiteSpace(model.GebruikerId) || string.IsNullOrWhiteSpace(model.Token))
                return View("OngeldigeLink");
            if (!ModelState.IsValid) return View(model);

            var gebruiker = await _userManager.FindByIdAsync(model.GebruikerId);
            if (gebruiker == null || !gebruiker.IsActief || gebruiker.IsVerwijderd == true)
                return View("OngeldigeLink");

            string token;
            try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token)); }
            catch (FormatException) { return View("OngeldigeLink"); }

            var resultaat = await _userManager.ResetPasswordAsync(gebruiker, token, model.Wachtwoord);
            if (!resultaat.Succeeded)
            {
                if (resultaat.Errors.Any(fout => fout.Code == "InvalidToken"))
                    return View("OngeldigeLink");
                foreach (var fout in resultaat.Errors)
                    ModelState.AddModelError(string.Empty, fout.Description);
                return View(model);
            }
            return RedirectToAction(nameof(ResetBevestigd));
        }

        [HttpGet]
        public IActionResult ResetBevestigd() => View();
    }
}

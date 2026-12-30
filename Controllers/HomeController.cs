namespace Zwemclub.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        public async Task<IActionResult> Index([FromServices] ZwemclubContext context)
        {
            var clubnaam = await context.Parameters.AsNoTracking()
                .Where(p => p.Naam == "Clubnaam").Select(p => p.Waarde).FirstOrDefaultAsync();
            ViewData["Clubnaam"] = string.IsNullOrWhiteSpace(clubnaam) ? "Zwemclub" : clubnaam;
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult ToegangGeweigerd()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            Response.StatusCode = StatusCodes.Status500InternalServerError;
            ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            return View();
        }

        [ActionName("StatusCode")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult HttpStatusCode(int code)
        {
            Response.StatusCode = code is >= 400 and <= 599 ? code : StatusCodes.Status404NotFound;
            ViewData["RequestId"] = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            return View(Response.StatusCode == StatusCodes.Status404NotFound ? "NotFound" : "Error");
        }
    }
}

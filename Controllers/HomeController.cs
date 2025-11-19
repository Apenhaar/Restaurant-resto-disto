using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Models;

namespace Restaurant.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<CustomUser> _userManager;

        public HomeController(
            ILogger<HomeController> logger,
            UserManager<CustomUser> userManager)
        {
            _logger = logger;
            _userManager = userManager;
        }

        public IActionResult HomePage()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        public IActionResult Inloggen(string? returnUrl = null)
        {
            return RedirectToAction("Login", "Gebruiker", new { returnUrl });
        }

        public IActionResult Reserveren()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        // PERSOONLIJKE PAGINA — enkel voor ingelogde gebruikers
        [Authorize]
        public async Task<IActionResult> Profiel()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction("Login", "Gebruiker");

            return View(user);
        }

        //  Error page
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
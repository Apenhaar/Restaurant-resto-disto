using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Models;
using Restaurant.Data.UnitOfWork;
using Restaurant.ViewModels;
using AutoMapper; // ✅ TOEGEVOEGD

namespace Restaurant.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<CustomUser> _userManager;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper; // ✅ TOEGEVOEGD

        public HomeController(
            ILogger<HomeController> logger,
            UserManager<CustomUser> userManager,
            IUnitOfWork unitOfWork,
            IMapper mapper) // ✅ TOEGEVOEGD
        {
            _logger = logger;
            _userManager = userManager;
            _unitOfWork = unitOfWork;
            _mapper = mapper; // ✅ TOEGEVOEGD
        }

        public async Task<IActionResult> HomePage()
        {
            // ✅ Haal geselecteerde recensies op en map met AutoMapper
            var recensies = await _unitOfWork.Reservaties.GetGeselecteerdeRecensiesAsync();
            var recensieViewModels = _mapper.Map<List<HomepageRecensieViewModel>>(recensies);

            ViewBag.Recensies = recensieViewModels;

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
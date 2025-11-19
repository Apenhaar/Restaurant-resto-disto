using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Restaurant.Data;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    public class GebruikerController : Controller
    {
        private readonly UserManager<CustomUser> _userManager;
        private readonly SignInManager<CustomUser> _signInManager;
        private readonly RestaurantContext _context;
        private readonly IMapper _mapper;

        public GebruikerController(
            UserManager<CustomUser> userManager,
            SignInManager<CustomUser> signInManager,
            RestaurantContext context,
            IMapper mapper)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
            _mapper = mapper;
        }

        private IEnumerable<SelectListItem> GetLandenSelectList()
        {
            return _context.Landen
                .Where(l => l.Actief)
                .Select(l => new SelectListItem
                {
                    Value = l.Id.ToString(),
                    Text = l.Naam
                })
                .ToList();
        }

        // --------------------------
        // GET: Register (stap 1: formulier)
        // --------------------------
        [HttpGet]
        public IActionResult Register()
        {
            var model = new RegisterViewModel
            {
                Landen = GetLandenSelectList()
            };
            return View(model);
        }

        // --------------------------
        // POST: Register (stap 1: validatie + email-check + bevestigingspagina)
        // --------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                // verplichte velden niet ingevuld → validatiefouten
                model.Landen = GetLandenSelectList();
                return View(model);
            }

            // Emailadres bestaat al?
            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "Dit emailadres is al geregistreerd.");
                model.Landen = GetLandenSelectList();
                return View(model);
            }

            // ⭐ AutoMapper doet de mapping naar CustomUser
            var user = _mapper.Map<CustomUser>(model);

            // Alles ok → toon bevestigingspagina
            // (hier wordt nog NIETS opgeslagen in de database)
            return View("RegisterBevestiging", model);
        }

        // --------------------------
        // POST: BevestigRegistratie (stap 2: effectief opslaan + rol klant + inloggen)
        // --------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BevestigRegistratie(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                // automatisch rol "Klant" geven
                var roleResult = await _userManager.AddToRoleAsync(user, "Klant");

                if (!roleResult.Succeeded)
                {
                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);

                    model.Landen = GetLandenSelectList();
                    return View(model);
                }

                // automatisch inloggen
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("HomePage", "Home");
                // normaal gezien komt dit niet vaak voor, maar we gaan terug naar formulier
                model.Landen = GetLandenSelectList();
                return View("Register", model);
            }

            try
            {
                var user = new CustomUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    Voornaam = model.Voornaam,
                    Achternaam = model.Achternaam,
                    Adres = model.Adres,
                    Huisnummer = model.Huisnummer,
                    Postcode = model.Postcode,
                    Gemeente = model.Gemeente,
                    LandId = model.LandId,
                    Actief = model.Actief
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (!result.Succeeded)
                {
                    // Systeemfout bij opslaan / identity errors
                    ModelState.AddModelError(string.Empty, "Er is een fout opgetreden bij het opslaan van uw account.");
                    foreach (var error in result.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);

                    model.Landen = GetLandenSelectList();
                    return View("Register", model);
                }

                // Rol klant toekennen (use case: rol klant)
                await _userManager.AddToRoleAsync(user, "Klant");

                // Automatisch inloggen
                await _signInManager.SignInAsync(user, isPersistent: false);

                // Doorsturen naar reservatieformulier (UseCase 3) - lege view is prima
                return RedirectToAction("Reserveren", "Home");
            }
            catch
            {
                // Systeemfout bij opslaan (exception)
                ModelState.AddModelError(string.Empty, "Er is een onverwachte fout opgetreden bij het opslaan. Probeer later opnieuw.");
                model.Landen = GetLandenSelectList();
                return View("Register", model);
            }
        }

        // --------------------------
        // GET: Login
        // --------------------------
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        // --------------------------
        // POST: Login
        // --------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Account niet gevonden.");
                return View(model);
            }

            if (!user.Actief)
            {
                ModelState.AddModelError(string.Empty, "Dit account is gedeactiveerd.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                isPersistent: false,
                lockoutOnFailure: false);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    return Redirect(model.ReturnUrl);

                return RedirectToAction("HomePage", "Home");
            }

            ModelState.AddModelError(string.Empty, "Onjuist wachtwoord.");
            return View(model);
        }

        // --------------------------
        // POST: Logout
        // --------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("HomePage", "Home");
        }
    }
}
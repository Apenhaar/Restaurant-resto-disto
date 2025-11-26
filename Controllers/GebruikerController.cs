using System.Net;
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
        // GET: Register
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
        // POST: Register
        // --------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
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

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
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
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            model.Landen = GetLandenSelectList();
            return View(model);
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
        // POST: Uitloggen
        // --------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("HomePage", "Home");
        }

        // --------------------------
        // GET: Wachtwoord vergeten (form)
        // --------------------------
        [HttpGet]
        public IActionResult WachtwoordVergeten()
        {
            return View(new WachtwoordVergetenViewModel());
        }

        // --------------------------
        // POST: Wachtwoord vergeten (email versturen)
        // --------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WachtwoordVergeten(WachtwoordVergetenViewModel model, [FromServices] IEmailService emailService)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Emailadres niet gevonden.");
                return View(model);
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebUtility.UrlEncode(token);

            var resetLink = Url.Action("ResetWachtwoord", "Gebruiker",
                new { email = model.Email, token = encodedToken }, Request.Scheme);

            var subject = "Wachtwoord resetten";
            var body = $"Beste {user.Voornaam} {user.Achternaam},\n\n" +
                       "Je ontving dit bericht omdat er een verzoek werd gedaan om het wachtwoord van je account te wijzigen.\n\n" +
                       $"Klik op de volgende link om je wachtwoord te resetten:\n\n{resetLink}\n\n" +
                       "Als je dit niet hebt aangevraagd, negeer dan deze e-mail.";

            var htmlBody = System.Net.WebUtility.HtmlEncode(body).Replace("\n", "<br/>");

            var result = await emailService.SendAsync(model.Email, subject, htmlBody);

            try
            {
                var sent = new SentEmail
                {
                    Ontvanger = model.Email,
                    Onderwerp = subject,
                    VerzendDatum = DateTime.UtcNow,
                    IsSuccessful = result.IsSuccess
                };

                _context.SentEmails.Add(sent);
                await _context.SaveChangesAsync();
            }
            catch
            { }

            return RedirectToAction(nameof(WachtwoordVergetenBevestiging));
        }

        // --------------------------
        // GET: Wachtwoord vergeten bevestiging
        // --------------------------
        [HttpGet]
        public IActionResult WachtwoordVergetenBevestiging()
        {
            return View();
        }

        // --------------------------
        // GET: Reset wachtwoord (laat formulier zien wanneer gebruiker op de link klikt)
        // --------------------------
        [HttpGet]
        public IActionResult ResetWachtwoord(string? token, string? email)
        {
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Ongeldige resetlink.";
                return RedirectToAction(nameof(WachtwoordVergeten));
            }

            var model = new ResetWachtwoordViewModel
            {
                Email = email,
                Token = token
            };

            return View(model);
        }

        // --------------------------
        // POST: Reset wachtwoord (nieuw wachtwoord toepassen)
        // --------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetWachtwoord(ResetWachtwoordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Account niet gevonden.");
                return View(model);
            }

            var decodedToken = WebUtility.UrlDecode(model.Token);
            var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.Password);

            if (result.Succeeded)
            {
                return RedirectToAction(nameof(ResetWachtwoordBevestiging));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            if (!result.Errors.Any())
            {
                ModelState.AddModelError(string.Empty, "Reset link niet geldig of verlopen.");
            }

            return View(model);
        }

        // --------------------------
        // GET: Reset wachtwoord bevestiging
        // --------------------------
        [HttpGet]
        public IActionResult ResetWachtwoordBevestiging()
        {
            return View();
        }

        // --------------------------
        // PROFILE: weergeven/bewerken profiel voor gebruiker die is ingelogd
        // --------------------------
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Gebruiker");

            var model = new ProfielViewModel
            {
                Id = user.Id,
                Voornaam = user.Voornaam,
                Achternaam = user.Achternaam,
                Email = user.Email,
                Adres = user.Adres,
                Huisnummer = user.Huisnummer,
                Postcode = user.Postcode,
                Gemeente = user.Gemeente,
                LandId = user.LandId,
                Landen = GetLandenSelectList()
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfielViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Landen = GetLandenSelectList();
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.Id!);
            if (user == null)
                return RedirectToAction("Login", "Gebruiker");

            if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                var other = await _userManager.FindByEmailAsync(model.Email);
                if (other != null && other.Id != user.Id)
                {
                    ModelState.AddModelError("Email", "Dit emailadres is al in gebruik.");
                    model.Landen = GetLandenSelectList();
                    return View(model);
                }

                user.Email = model.Email;
                user.UserName = model.Email;
            }

            user.Voornaam = model.Voornaam;
            user.Achternaam = model.Achternaam;
            user.Adres = model.Adres;
            user.Huisnummer = model.Huisnummer;
            user.Postcode = model.Postcode;
            user.Gemeente = model.Gemeente;
            user.LandId = model.LandId;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Er is een fout opgetreden bij het opslaan.");
                foreach (var err in result.Errors)
                    ModelState.AddModelError(string.Empty, err.Description);

                model.Landen = GetLandenSelectList();
                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Profiel opgeslagen.";
            return RedirectToAction("Edit", "Gebruiker");
        }

        // --------------------------
        // VERWIJDER ACCOUNT: gebruiker kan eigen account verwijderen
        // --------------------------
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction("Login", "Gebruiker");

            var rollen = await _userManager.GetRolesAsync(user);

            user.Voornaam = "<<Verwijderd>>";
            user.Achternaam = "<<Verwijderd>>";
            user.Adres = string.Empty;
            user.Huisnummer = string.Empty;
            user.Postcode = string.Empty;
            user.Gemeente = string.Empty;

            user.Email = string.Empty;
            user.UserName = $"deleted-{user.Id}";

            user.Actief = false;

            var updateResult = await _userManager.UpdateAsync(user);

            if (updateResult.Succeeded)
            {
                if (rollen.Any())
                    await _userManager.RemoveFromRolesAsync(user, rollen);

                await _signInManager.SignOutAsync();

                TempData["Message"] = "Je account is verwijderd.";
                return RedirectToAction("HomePage", "Home");
            }
            else
            {
                TempData["Fout"] = "Er is een fout opgetreden bij het verwijderen van je account.";
                return RedirectToAction("Edit", "Gebruiker");
            }
        }
    }
}
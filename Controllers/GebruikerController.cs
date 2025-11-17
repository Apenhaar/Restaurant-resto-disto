using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Models;
using Restaurant.ViewModels;
using Restaurant.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Restaurant.Controllers
{
    public class GebruikerController : Controller
    {
        private readonly UserManager<CustomUser> _userManager;
        private readonly SignInManager<CustomUser> _signInManager;
        private readonly RestaurantContext _context;

        public GebruikerController(
            UserManager<CustomUser> userManager,
            SignInManager<CustomUser> signInManager,
            RestaurantContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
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

            var user = new CustomUser
            {
                UserName = model.Email,
                Email = model.Email,
                Voornaam = model.Voornaam,
                Achternaam = model.Achternaam,
                LandId = model.LandId,
                Actief = model.Actief
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                // GEEN AddToRoleAsync totdat rollen 100% bestaan
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Home");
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

                return RedirectToAction("Index", "Home");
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
            return RedirectToAction("Index", "Home");
        }
    }
}
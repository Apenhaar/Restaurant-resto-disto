using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Restaurant.Data;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    // Alleen eigenaar mag dit zien
    [Authorize(Roles = "Eigenaar")]
    public class AccountBeheerController : Controller
    {
        private readonly UserManager<CustomUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly RestaurantContext _context;
        private readonly IMapper _mapper;

        public AccountBeheerController(
            UserManager<CustomUser> userManager,
            RoleManager<IdentityRole> roleManager,
            RestaurantContext context,
            IMapper mapper)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _mapper = mapper;
        }

        /// <summary>
        /// Bouwt de lijst van medewerkers op met AutoMapper.
        /// Mapping CustomUser -> MedewerkerListViewModel gebeurt in MapperProfile.
        /// Rol wordt achteraf nog manueel ingevuld.
        /// </summary>
        private async Task<List<MedewerkerListViewModel>> BouwGebruikerLijstAsync()
        {
            var users = _userManager.Users.ToList();

            // ⭐ AutoMapper doet hier de basis-mapping
            var lijst = _mapper.Map<List<MedewerkerListViewModel>>(users);

            // Rol en Actief eventueel expliciet zetten / overschrijven
            for (int i = 0; i < users.Count; i++)
            {
                var user = users[i];
                var rollen = await _userManager.GetRolesAsync(user);
                lijst[i].Rol = rollen.FirstOrDefault() ?? "-";
                lijst[i].Actief = user.Actief;
            }

            return lijst;
        }

        private IEnumerable<SelectListItem> BouwRollenSelectList()
        {
            return _roleManager.Roles
                .Select(r => new SelectListItem
                {
                    Value = r.Name,   // rolnaam als value
                    Text = r.Name
                })
                .ToList();
        }

        private IEnumerable<SelectListItem> BouwLandenSelectList()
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

        // DASHBOARD
        public IActionResult Index()
        {
            // Dashboard heeft voorlopig geen model nodig
            return View();
        }

        // OVERZICHT GEBRUIKERS
        public async Task<IActionResult> GebruikersOverzicht()
        {
            var model = await BouwGebruikerLijstAsync();
            return View(model);
        }

        // TOEVOEGEN (GET)
        [HttpGet]
        public IActionResult Create()
        {
            var model = new MedewerkerFormViewModel
            {
                Rollen = BouwRollenSelectList(),
                Landen = BouwLandenSelectList()
            };
            return View("Edit", model);
        }

        // TOEVOEGEN (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedewerkerFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Rollen = BouwRollenSelectList();
                model.Landen = BouwLandenSelectList();
                return View("Edit", model);
            }

            // Email reeds in gebruik?
            var existing = await _userManager.FindByEmailAsync(model.Email);
            if (existing != null)
            {
                ModelState.AddModelError("Email", "Dit emailadres is al in gebruik.");
                model.Rollen = BouwRollenSelectList();
                model.Landen = BouwLandenSelectList();
                return View("Edit", model);
            }

            if (string.IsNullOrWhiteSpace(model.TijdelijkWachtwoord))
            {
                ModelState.AddModelError("TijdelijkWachtwoord", "Tijdelijk wachtwoord is verplicht.");
                model.Rollen = BouwRollenSelectList();
                model.Landen = BouwLandenSelectList();
                return View("Edit", model);
            }

            // ⭐ AutoMapper: MedewerkerFormViewModel -> CustomUser
            var user = _mapper.Map<CustomUser>(model);

            IdentityResult result;
            try
            {
                result = await _userManager.CreateAsync(user, model.TijdelijkWachtwoord);
            }
            catch
            {
                // systeemfout bij opslaan
                ModelState.AddModelError(string.Empty, "Er is een systeemfout opgetreden bij het opslaan.");
                model.Rollen = BouwRollenSelectList();
                model.Landen = BouwLandenSelectList();
                return View("Edit", model);
            }

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                model.Rollen = BouwRollenSelectList();
                model.Landen = BouwLandenSelectList();
                return View("Edit", model);
            }

            // rol toewijzen (model.GeselecteerdeRol is de rolnaam)
            await _userManager.AddToRoleAsync(user, model.GeselecteerdeRol);

            // TODO: mail met resetlink sturen (use case)

            return RedirectToAction(nameof(Index));
        }

        // WIJZIGEN (GET)
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // haal rol op
            var rollen = await _userManager.GetRolesAsync(user);
            var toegewezenRol = rollen.FirstOrDefault() ?? "";

            // ⭐ AutoMapper doet de basis-mapping
            var model = _mapper.Map<MedewerkerFormViewModel>(user);

            // ⭐ Zelf de extra velden toevoegen
            model.GeselecteerdeRol = toegewezenRol;
            model.Rollen = BouwRollenSelectList();
            model.Landen = BouwLandenSelectList();

            return View(model);
        }

        // WIJZIGEN (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(MedewerkerFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Rollen = BouwRollenSelectList();
                model.Landen = BouwLandenSelectList();
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.Id!);
            if (user == null) return NotFound();

            // e-mail wijzigen → check of die niet bij iemand anders hoort
            var andere = await _userManager.FindByEmailAsync(model.Email);
            if (andere != null && andere.Id != user.Id)
            {
                ModelState.AddModelError("Email", "Dit emailadres is al in gebruik.");
                model.Rollen = BouwRollenSelectList();
                model.Landen = BouwLandenSelectList();
                return View(model);
            }

            // bestaande user updaten via AutoMapper
            _mapper.Map(model, user);
            user.UserName = model.Email; // expliciet, zodat login op email blijft

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Er is een fout opgetreden bij het opslaan.");
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                model.Rollen = BouwRollenSelectList();
                model.Landen = BouwLandenSelectList();
                return View(model);
            }

            // Rollen aanpassen
            var huidigeRollen = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, huidigeRollen);
            await _userManager.AddToRoleAsync(user, model.GeselecteerdeRol);

            return RedirectToAction(nameof(Index));
        }

        // VERWIJDEREN (soft delete)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var rollen = await _userManager.GetRolesAsync(user);

            // Als dit een eigenaar is → check of hij de laatste is
            if (rollen.Contains("Eigenaar"))
            {
                var eigenaars = await _userManager.GetUsersInRoleAsync("Eigenaar");
                if (eigenaars.Count <= 1)
                {
                    TempData["Fout"] = "De laatste eigenaar kan niet verwijderd worden.";
                    return RedirectToAction(nameof(Index));
                }
            }

            // Verwijderen account volgens specs:
            user.Voornaam = "<>";
            user.Achternaam = "<>";
            user.Adres = "<>";
            user.Huisnummer = "<>";
            user.Postcode = "<>";
            user.Gemeente = "<>";
            user.Actief = false;

            var updateResult = await _userManager.UpdateAsync(user);

            if (updateResult.Succeeded)
            {
                // Rollen verwijderen
                await _userManager.RemoveFromRolesAsync(user, rollen);
            }
            else
            {
                TempData["Fout"] = "Er is een fout opgetreden bij het verwijderen.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}

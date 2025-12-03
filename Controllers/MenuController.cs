 using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    public class MenuController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly RestaurantContext _context;

        // 1 plek waar we de naam van het drank-type bijhouden
        private const string DRANK_TYPE_NAME = "Dranken";

        public MenuController(IUnitOfWork unitOfWork, IMapper mapper, RestaurantContext context)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _context = context;
        }

        // ✅ Publieke menupagina voor klanten
        public async Task<IActionResult> Index()
        {
            // Let op: hier gebruik je nog steeds je eigen logica (type 1/2 of iets anders)
            var eten = await _unitOfWork.Producten.GetProductenPerTypeAsync(2);
            var drinken = await _unitOfWork.Producten.GetProductenPerTypeAsync(1);

            var viewModel = new MenuViewModel
            {
                EtenProducten = MapProductenNaarViewModel(eten),
                DrinkenProducten = MapProductenNaarViewModel(drinken)
            };

            return View(viewModel);
        }

        // ✅ Beheer GERECHTEN (Eigenaar + Kok)
        [Authorize(Roles = "Eigenaar,Kok")]
        public async Task<IActionResult> Beheer()
        {
            var producten = await _context.Producten
                .Include(p => p.Categorie)
                    .ThenInclude(c => c.Type)
                .Include(p => p.PrijsProducten)
                .Where(p => p.Categorie.Type.Naam != DRANK_TYPE_NAME) // alles behalve Dranken
                .OrderBy(p => p.Categorie.Type.Naam)
                .ThenBy(p => p.Categorie.Naam)
                .ThenBy(p => p.Naam)
                .ToListAsync();

            var viewModels = MapProductenNaarViewModel(producten);

            return View(viewName: "Beheer", model: viewModels);
        }

        // ✅ Beheer DRANKEN (Eigenaar + Ober)
        [Authorize(Roles = "Eigenaar,Ober")]
        public async Task<IActionResult> BeheerDranken()
        {
            var producten = await _context.Producten
                .Include(p => p.Categorie)
                    .ThenInclude(c => c.Type)
                .Include(p => p.PrijsProducten)
                .Where(p => p.Categorie.Type.Naam == DRANK_TYPE_NAME) // enkel Dranken
                .OrderBy(p => p.Categorie.Type.Naam)
                .ThenBy(p => p.Categorie.Naam)
                .ThenBy(p => p.Naam)
                .ToListAsync();

            var viewModels = MapProductenNaarViewModel(producten);

            // zelfde view als gerechtenbeheer
            return View(viewName: "Beheer", model: viewModels);
        }

        // ✅ GET: nieuw product (gerecht of drank)
        [Authorize(Roles = "Eigenaar,Kok,Ober")]
        [HttpGet]
        public IActionResult Create(string? bron)
        {
            bool isDrank;

            if (User.IsInRole("Ober"))
            {
                isDrank = true;   // ober werkt altijd met dranken
            }
            else if (User.IsInRole("Kok"))
            {
                isDrank = false;  // kok werkt altijd met gerechten
            }
            else
            {
                // eigenaar: kijkt naar query-parameter bron=drank
                isDrank = string.Equals(bron, "drank", StringComparison.OrdinalIgnoreCase);
            }

            ViewData["IsDrank"] = isDrank;

            var model = new ProductFormViewModel
            {
                Categorieen = BouwCategorieSelectList(isDrank),
                DatumVanaf = DateTime.Today
            };

            return View("Edit", model);
        }

        // ✅ GET: product wijzigen
        [Authorize(Roles = "Eigenaar,Kok,Ober")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Producten
                .Include(p => p.Categorie)
                    .ThenInclude(c => c.Type)
                .Include(p => p.PrijsProducten)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            bool isDrank = product.Categorie.Type.Naam == DRANK_TYPE_NAME;
            ViewData["IsDrank"] = isDrank;

            // Rol-checks
            if (User.IsInRole("Kok") && isDrank)
                return Forbid(); // kok mag geen dranken

            if (User.IsInRole("Ober") && !isDrank)
                return Forbid(); // ober mag geen gerechten

            var model = _mapper.Map<ProductFormViewModel>(product);
            model.HuidigePrijs = BerekenHuidigePrijs(product);
            model.Categorieen = BouwCategorieSelectList(isDrank);

            return View(model);
        }

        // ✅ POST: create + edit
        [Authorize(Roles = "Eigenaar,Kok,Ober")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductFormViewModel model)
        {
            // categorie ophalen → nodig om te weten of het drank/gerecht is
            Categorie? categorie = null;
            if (model.CategorieId != 0)
            {
                categorie = await _context.Categorieen
                    .Include(c => c.Type)
                    .FirstOrDefaultAsync(c => c.Id == model.CategorieId);
            }

            bool isDrank = categorie?.Type.Naam == DRANK_TYPE_NAME;
            ViewData["IsDrank"] = isDrank;

            if (!ModelState.IsValid)
            {
                model.Categorieen = BouwCategorieSelectList(isDrank);
                return View(model);
            }

            if (categorie == null)
            {
                ModelState.AddModelError("CategorieId", "Ongeldige categorie.");
                model.Categorieen = BouwCategorieSelectList(isDrank);
                return View(model);
            }

            // Rol-checks op basis van gekozen categorie
            if (User.IsInRole("Kok") && isDrank)
                return Forbid();

            if (User.IsInRole("Ober") && !isDrank)
                return Forbid();

            Product product;

            if (model.Id == null || model.Id == 0)
            {
                // Nieuw product
                product = _mapper.Map<Product>(model);
                product.CategorieId = model.CategorieId;

                _context.Producten.Add(product);
                await _context.SaveChangesAsync(); // zodat product.Id bestaat

                product.PrijsProducten ??= new List<PrijsProduct>();
            }
            else
            {
                // Bestaand product
                product = await _context.Producten
                    .Include(p => p.Categorie)
                        .ThenInclude(c => c.Type)
                    .Include(p => p.PrijsProducten)
                    .FirstOrDefaultAsync(p => p.Id == model.Id.Value);

                if (product == null)
                    return NotFound();

                bool productIsDrank = product.Categorie.Type.Naam == DRANK_TYPE_NAME;

                if (User.IsInRole("Kok") && productIsDrank)
                    return Forbid();

                if (User.IsInRole("Ober") && !productIsDrank)
                    return Forbid();

                _mapper.Map(model, product);
                product.CategorieId = model.CategorieId;
                _context.Producten.Update(product);
            }

            // ✅ Prijsbeheer
            product.PrijsProducten ??= new List<PrijsProduct>();

            var nieuwePrijs = model.HuidigePrijs ?? 0;

            if (!product.PrijsProducten.Any())
            {
                product.PrijsProducten.Add(new PrijsProduct
                {
                    ProductId = product.Id,
                    DatumVanaf = DateTime.Now,
                    Prijs = nieuwePrijs
                });
            }
            else
            {
                var laatstePrijs = product.PrijsProducten
                    .OrderByDescending(pp => pp.DatumVanaf)
                    .First();

                if (laatstePrijs.Prijs != nieuwePrijs)
                {
                    laatstePrijs.Prijs = nieuwePrijs;
                    laatstePrijs.DatumVanaf = DateTime.Now;
                }
            }

            await _context.SaveChangesAsync();

            // Redirect op basis van type
            if (isDrank)
                return RedirectToAction(nameof(BeheerDranken));
            else
                return RedirectToAction(nameof(Beheer));
        }

        // ✅ POST: product verwijderen
        [Authorize(Roles = "Eigenaar,Kok,Ober")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Producten
                .Include(p => p.Categorie)
                    .ThenInclude(c => c.Type)
                .Include(p => p.PrijsProducten)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            bool isDrank = product.Categorie.Type.Naam == DRANK_TYPE_NAME;

            // rol-checks
            if (User.IsInRole("Kok") && isDrank)
                return Forbid();

            if (User.IsInRole("Ober") && !isDrank)
                return Forbid();

            // lopende bestellingen?
            var heeftLopendeBestellingen = await _context.Bestellingen
                .Include(b => b.Status)
                .AnyAsync(b => b.ProductId == id && b.Status.Naam == "In Behandeling");

            if (heeftLopendeBestellingen)
            {
                TempData["Fout"] = "Dit product wordt gebruikt in lopende bestellingen en kan niet worden verwijderd.";

                if (isDrank)
                    return RedirectToAction(nameof(BeheerDranken));
                else
                    return RedirectToAction(nameof(Beheer));
            }

            // Eerst prijsregels weg
            if (product.PrijsProducten != null && product.PrijsProducten.Any())
            {
                _context.PrijsProducten.RemoveRange(product.PrijsProducten);
            }

            _context.Producten.Remove(product);
            await _context.SaveChangesAsync();

            if (isDrank)
                return RedirectToAction(nameof(BeheerDranken));
            else
                return RedirectToAction(nameof(Beheer));
        }

        // ====== HELPER METHODS ======

        private List<ProductViewModel> MapProductenNaarViewModel(List<Product> producten)
        {
            var viewModels = _mapper.Map<List<ProductViewModel>>(producten);

            foreach (var vm in viewModels)
            {
                var product = producten.First(p => p.Id == vm.Id);
                vm.HuidigePrijs = BerekenHuidigePrijs(product);
            }

            return viewModels;
        }

        private decimal BerekenHuidigePrijs(Product product)
        {
            return product.PrijsProducten
                .Where(pp => pp.DatumVanaf <= DateTime.Now)
                .OrderByDescending(pp => pp.DatumVanaf)
                .Select(pp => pp.Prijs)
                .FirstOrDefault();
        }

        // ⬇️ Categorie-lijst: dranken vs alles-behalve-dranken
        private IEnumerable<SelectListItem> BouwCategorieSelectList(bool? isDrankContext = null)
        {
            var query = _context.Categorieen
                .Include(c => c.Type)
                .AsQueryable();

            if (isDrankContext.HasValue)
            {
                if (isDrankContext.Value)
                {
                    // alleen Dranken
                    query = query.Where(c => c.Type.Naam == DRANK_TYPE_NAME);
                }
                else
                {
                    // alles behalve Dranken → dus ook Desserts, Specials, Eten, ...
                    query = query.Where(c => c.Type.Naam != DRANK_TYPE_NAME);
                }
            }
            else if (User.IsInRole("Kok"))
            {
                query = query.Where(c => c.Type.Naam != DRANK_TYPE_NAME);
            }
            else if (User.IsInRole("Ober"))
            {
                query = query.Where(c => c.Type.Naam == DRANK_TYPE_NAME);
            }
            // Eigenaar zonder context: ziet alles (komt bijna niet voor)

            return query
                .OrderBy(c => c.Type.Naam)
                .ThenBy(c => c.Naam)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = $"{c.Type.Naam} - {c.Naam}"
                })
                .ToList();
        }
    }
}
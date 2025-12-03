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

        public MenuController(IUnitOfWork unitOfWork, IMapper mapper, RestaurantContext context)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _context = context;
        }

        // ✅ Publieke menupagina voor klanten
        public async Task<IActionResult> Index()
        {
            // ✅ Haal alle eetbare items op (TypeId 2, 3, 4)
            var eten = await _unitOfWork.Producten.GetProductenPerTypeIdsAsync(new List<int> { 2, 3, 4 });
            var drinken = await _unitOfWork.Producten.GetProductenPerTypeAsync(1);

            var viewModel = new MenuViewModel
            {
                EtenProducten = MapProductenNaarViewModel(eten),
                DrinkenProducten = MapProductenNaarViewModel(drinken)
            };

            return View(viewModel);
        }

        // ✅ Beheerpagina voor kok/eigenaar: overzicht gerechten
        [Authorize(Roles = "Kok,Eigenaar")]
        public async Task<IActionResult> Beheer()
        {
            var producten = await _context.Producten
                .Include(p => p.Categorie)
                    .ThenInclude(c => c.Type)
                .Include(p => p.PrijsProducten)
                .OrderBy(p => p.Categorie.Type.Naam)
                .ThenBy(p => p.Categorie.Naam)
                .ThenBy(p => p.Naam)
                .ToListAsync();

            var viewModels = MapProductenNaarViewModel(producten);

            return View(viewName: "Beheer", model: viewModels);
        }

        // ✅ GET: nieuw gerecht
        [Authorize(Roles = "Kok,Eigenaar")]
        [HttpGet]
        public IActionResult Create()
        {
            var model = new ProductFormViewModel
            {
                Categorieen = BouwCategorieSelectList(),
                DatumVanaf = DateTime.Today
            };

            return View("Edit", model);
        }

        // ✅ GET: gerecht wijzigen
        [Authorize(Roles = "Kok,Eigenaar")]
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

            var model = _mapper.Map<ProductFormViewModel>(product);
            model.HuidigePrijs = BerekenHuidigePrijs(product);
            model.Categorieen = BouwCategorieSelectList();

            return View(model);
        }

        // ✅ POST: create + edit
        [Authorize(Roles = "Kok,Eigenaar")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProductFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categorieen = BouwCategorieSelectList();
                return View(model);
            }

            Product product;

            if (model.Id == null || model.Id == 0)
            {
                // Nieuw gerecht
                product = _mapper.Map<Product>(model);
                product.CategorieId = model.CategorieId;

                _context.Producten.Add(product);
                await _context.SaveChangesAsync(); // zodat product.Id bestaat voor prijs

                product.PrijsProducten ??= new List<PrijsProduct>();
            }
            else
            {
                // Bestaand gerecht
                product = await _context.Producten
                    .Include(p => p.PrijsProducten)
                    .FirstOrDefaultAsync(p => p.Id == model.Id.Value);

                if (product == null)
                    return NotFound();

                _mapper.Map(model, product);
                product.CategorieId = model.CategorieId;
                _context.Producten.Update(product);
            }

            // ✅ Prijsbeheer: laatste prijsregel aanpassen (of eerste aanmaken)
            product.PrijsProducten ??= new List<PrijsProduct>();

            var nieuwePrijs = model.HuidigePrijs ?? 0;

            // nog geen prijsregels? → eerste aanmaken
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
                // laatste prijsregel ophalen
                var laatstePrijs = product.PrijsProducten
                    .OrderByDescending(pp => pp.DatumVanaf)
                    .First();

                // alleen updaten als er effectief iets verandert
                if (laatstePrijs.Prijs != nieuwePrijs)
                {
                    laatstePrijs.Prijs = nieuwePrijs;
                    laatstePrijs.DatumVanaf = DateTime.Now;
                }
            }

            await _context.SaveChangesAsync();

            // Definition of Done: menu direct bijgewerkt → klanten zien nieuwe prijs/gegevens
            return RedirectToAction(nameof(Beheer));
        }

        // ✅ POST: gerecht verwijderen
        [Authorize(Roles = "Kok,Eigenaar")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            // Use case: controleren op lopende bestellingen
            var heeftLopendeBestellingen = await _context.Bestellingen
                .Include(b => b.Status)
                .AnyAsync(b => b.ProductId == id && b.Status.Naam == "In Behandeling");

            if (heeftLopendeBestellingen)
            {
                TempData["Fout"] = "Dit gerecht wordt gebruikt in lopende bestellingen en kan niet worden verwijderd.";
                return RedirectToAction(nameof(Beheer));
            }

            // Haal product + prijsregels op
            var product = await _context.Producten
                .Include(p => p.PrijsProducten)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            // ✅ Eerst gekoppelde prijsregels verwijderen (anders FK-fout)
            if (product.PrijsProducten != null && product.PrijsProducten.Any())
            {
                _context.PrijsProducten.RemoveRange(product.PrijsProducten);
            }

            // Daarna het product zelf verwijderen
            _context.Producten.Remove(product);
            await _context.SaveChangesAsync();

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

        private IEnumerable<SelectListItem> BouwCategorieSelectList()
        {
            return _context.Categorieen
                .Include(c => c.Type)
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
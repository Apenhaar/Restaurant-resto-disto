using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Kok,Eigenaar")]
    public class CategorieController : Controller
    {
        private readonly RestaurantContext _context;
        private readonly IMapper _mapper;

        public CategorieController(RestaurantContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        private IEnumerable<SelectListItem> BouwTypeSelectList()
        {
            return _context.CategorieTypes
                .Where(t => t.Actief)
                .OrderBy(t => t.Naam)
                .Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Naam
                })
                .ToList();
        }

        // ✅ OVERZICHT
        public async Task<IActionResult> Index()
        {
            var lijst = await _context.Categorieen
                .Include(c => c.Type)
                .OrderBy(c => c.Type.Naam)
                .ThenBy(c => c.Naam)
                .ToListAsync();

            return View(lijst);
        }

        // ✅ CREATE - GET
        [HttpGet]
        public IActionResult Create()
        {
            var model = new CategorieFormViewModel
            {
                Types = BouwTypeSelectList()
            };
            return View("Edit", model);
        }

        // ✅ EDIT - GET
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var cat = await _context.Categorieen.FindAsync(id);
            if (cat == null) return NotFound();

            var model = _mapper.Map<CategorieFormViewModel>(cat);
            model.Types = BouwTypeSelectList();

            return View(model);
        }

        // ✅ CREATE + EDIT - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CategorieFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Types = BouwTypeSelectList();
                return View(model);
            }

            bool bestaat = await _context.Categorieen
                .AnyAsync(c =>
                    c.Naam == model.Naam &&
                    c.TypeId == model.TypeId &&
                    (model.Id == null || c.Id != model.Id));

            if (bestaat)
            {
                ModelState.AddModelError("Naam",
                    "Er bestaat al een categorie met deze naam voor dit type.");
                model.Types = BouwTypeSelectList();
                return View(model);
            }

            if (model.Id == null)
            {
                var cat = _mapper.Map<Categorie>(model);
                cat.Actief = true;
                _context.Categorieen.Add(cat);
            }
            else
            {
                var cat = await _context.Categorieen.FindAsync(model.Id.Value);
                if (cat == null) return NotFound();
                _mapper.Map(model, cat);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ✅ VERWIJDEREN - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var categorie = await _context.Categorieen
                .Include(c => c.Producten)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (categorie == null)
            {
                return NotFound();
            }

            // 👉 Use case: categorie bevat gerechten → eerst herplaatsen
            if (categorie.Producten != null && categorie.Producten.Any())
            {
                // eventueel kan je hier TempData["Fout"] zetten, maar we sturen je
                // netjes door naar de herplaats-pagina:
                return RedirectToAction(nameof(Reassign), new { id = id });
            }

            _context.Categorieen.Remove(categorie);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // ✅ HERPLAATSEN - GET
        [HttpGet]
        public async Task<IActionResult> Reassign(int id)
        {
            var categorie = await _context.Categorieen
                .Include(c => c.Producten)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (categorie == null) return NotFound();

            var model = new CategorieHerplaatsViewModel
            {
                TeVerwijderenCategorieId = categorie.Id,
                TeVerwijderenNaam = categorie.Naam,
                Producten = categorie.Producten.ToList(),
                Categorieen = _context.Categorieen
                    .Where(c => c.Id != id)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.Naam
                    })
                    .ToList()
            };

            return View(model);
        }

        // ✅ HERPLAATSEN - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reassign(CategorieHerplaatsViewModel model)
        {
            if (model.NieuweCategorieId == 0)
            {
                ModelState.AddModelError("", "Kies een nieuwe categorie.");

                model.Producten = await _context.Producten
                    .Where(p => p.CategorieId == model.TeVerwijderenCategorieId)
                    .ToListAsync();

                model.Categorieen = _context.Categorieen
                    .Where(c => c.Id != model.TeVerwijderenCategorieId)
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.Naam
                    })
                    .ToList();

                return View(model);
            }

            var producten = await _context.Producten
                .Where(p => p.CategorieId == model.TeVerwijderenCategorieId)
                .ToListAsync();

            foreach (var p in producten)
            {
                p.CategorieId = model.NieuweCategorieId;
            }

            var categorie = await _context.Categorieen
                .FindAsync(model.TeVerwijderenCategorieId);

            if (categorie != null)
            {
                _context.Categorieen.Remove(categorie);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
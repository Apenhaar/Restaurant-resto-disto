using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data;
using Restaurant.Models;
using Restaurant.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Eigenaar")]
    public class ParameterController : Controller
    {
        private readonly RestaurantContext _context;

        public ParameterController(RestaurantContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var parameters = await _context.Parameters
                .OrderBy(p => p.Naam)
                .ToListAsync();

            var vm = parameters.Select(p => new ParameterViewModel
            {
                Id = p.Id,
                Naam = p.Naam,
                Waarde = p.Waarde
            }).ToList();

            return View(vm);
        }

        // GET: Create or Edit
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (!id.HasValue)
            {
                return View(new ParameterViewModel());
            }

            var param = await _context.Parameters.FindAsync(id.Value);
            if (param == null) return NotFound();

            var vm = new ParameterViewModel
            {
                Id = param.Id,
                Naam = param.Naam,
                Waarde = param.Waarde
            };

            return View(vm);
        }

        // POST: Create or Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ParameterViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Naam))
            {
                ModelState.AddModelError(nameof(model.Naam), "Naam is verplicht.");
            }

            var enforceInt = false;
            Parameter? existing = null;
            if (model.Id > 0)
            {
                existing = await _context.Parameters.FindAsync(model.Id);
                if (existing != null)
                {
                    if (int.TryParse(existing.Waarde, out _))
                        enforceInt = true;
                }
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(model.Naam))
                {
                    var lower = model.Naam.ToLowerInvariant();
                    if (lower.Contains("min") || lower.Contains("max") || lower.Contains("personen") || lower.Contains("aantal"))
                        enforceInt = true;
                }
            }

            if (enforceInt && !int.TryParse(model.Waarde, out _))
            {
                ModelState.AddModelError(nameof(model.Waarde), "Waarde moet een geheel getal zijn.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                if (model.Id > 0)
                {
                    if (existing == null) return NotFound();

                    existing.Naam = model.Naam;
                    existing.Waarde = model.Waarde;
                    _context.Parameters.Update(existing);
                }
                else
                {
                    var nieuw = new Parameter
                    {
                        Naam = model.Naam,
                        Waarde = model.Waarde
                    };
                    _context.Parameters.Add(nieuw);
                }

                await _context.SaveChangesAsync();

                ParameterCache.Reload(_context);

                TempData["Success"] = "Parameter opgeslagen.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                // systeemfout bij opslaan: behoud oude waarde en toon foutmelding
                ModelState.AddModelError(string.Empty, "Er is een systeemfout opgetreden bij het opslaan.");
                return View(model);
            }
        }

        // POST: Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var param = await _context.Parameters.FindAsync(id);
            if (param == null) return NotFound();

            try
            {
                _context.Parameters.Remove(param);
                await _context.SaveChangesAsync();

                ParameterCache.Reload(_context);

                TempData["Success"] = "Parameter verwijderd.";
            }
            catch (Exception)
            {
                TempData["Fout"] = "Er is een fout opgetreden bij het verwijderen van de parameter.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
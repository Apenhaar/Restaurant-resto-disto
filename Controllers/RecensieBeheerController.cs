using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.ViewModels;
using AutoMapper; // ✅ TOEGEVOEGD

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Eigenaar")]
    public class RecensieBeheerController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper; // ✅ TOEGEVOEGD

        public RecensieBeheerController(IUnitOfWork unitOfWork, IMapper mapper) // ✅ AANGEPAST
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper; // ✅ TOEGEVOEGD
        }

        // GET: Overzicht van alle recensies
        public async Task<IActionResult> Index()
        {
            try
            {
                var alleRecensies = await _unitOfWork.Reservaties.GetRecensiesMetEvaluatieAsync();

                // ✅ Gebruik AutoMapper voor de mapping
                var geselecteerd = _mapper.Map<List<RecensieBeheerViewModel>>(
                    alleRecensies.Where(r => r.ToonOpHomepage).ToList()
                );

                var andere = _mapper.Map<List<RecensieBeheerViewModel>>(
                    alleRecensies.Where(r => !r.ToonOpHomepage).ToList()
                );

                var viewModel = new RecensieBeheerOverzichtViewModel
                {
                    GeselecteerdeRecensies = geselecteerd,
                    AndereRecensies = andere
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden recensies: {ex.Message}";
                return View(new RecensieBeheerOverzichtViewModel());
            }
        }

        // POST: Toggle ToonOpHomepage
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleHomepage(int reservatieId, bool toonOpHomepage)
        {
            try
            {
                var reservatie = await _unitOfWork.Reservaties.GetByIdAsync(reservatieId);
                if (reservatie == null)
                {
                    return Json(new { success = false, message = "Reservatie niet gevonden" });
                }

                if (!reservatie.EvaluatieAantalSterren.HasValue)
                {
                    return Json(new { success = false, message = "Deze reservatie heeft geen evaluatie" });
                }

                reservatie.ToonOpHomepage = toonOpHomepage;
                _unitOfWork.Reservaties.Update(reservatie);
                await _unitOfWork.SaveChangesAsync();

                var status = toonOpHomepage ? "toegevoegd aan" : "verwijderd van";
                return Json(new { success = true, message = $"Recensie {status} homepage" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.ViewModels;
using AutoMapper;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Eigenaar")]
    public class RecensieBeheerController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private const int MAX_HOMEPAGE_RECENSIES = 5; // ✅ NIEUW: Constante voor limiet

        public RecensieBeheerController(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        // GET: Overzicht van alle recensies
        public async Task<IActionResult> Index()
        {
            try
            {
                var alleRecensies = await _unitOfWork.Reservaties.GetRecensiesMetEvaluatieAsync();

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

                // ✅ NIEUW: Check limiet bij toevoegen
                if (toonOpHomepage)
                {
                    var aantalGeselecteerd = await _unitOfWork.Reservaties.GetRecensiesMetEvaluatieAsync();
                    var huidigAantal = aantalGeselecteerd.Count(r => r.ToonOpHomepage);

                    if (huidigAantal >= MAX_HOMEPAGE_RECENSIES)
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"Maximum aantal recensies ({MAX_HOMEPAGE_RECENSIES}) bereikt. Verwijder eerst een andere recensie."
                        });
                    }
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
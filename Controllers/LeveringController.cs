using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.ViewModels;
using AutoMapper; // ✅ TOEGEVOEGD

namespace Restaurant.Controllers
{
    public class LeveringController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper; // ✅ TOEGEVOEGD

        public LeveringController(IUnitOfWork unitOfWork, IMapper mapper) // ✅ AANGEPAST
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper; // ✅ TOEGEVOEGD
        }


        [Authorize(Roles = "Kok")]
        public async Task<IActionResult> KokBestellingen()
        {
            try
            {
                //  Haal alle eten-bestellingen op (alle statussen)
                var alleBestellingen = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();

                var etenBestellingen = alleBestellingen
                    .Where(b => b.Product?.Categorie?.TypeId == 2) // ✅ Alleen eten, ALLE statussen
                    .OrderBy(b => b.TijdstipBestelling)
                    .ToList();

                
                var viewModel = _mapper.Map<List<KokBestellingViewModel>>(etenBestellingen);

                return View("~/Views/Levering/KokBestellingen.cshtml", viewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden bestellingen: {ex.Message}";
                return View("~/Views/Levering/KokBestellingen.cshtml", new List<KokBestellingViewModel>());
            }
        }


        [HttpPost]
        [Authorize(Roles = "Kok")]
        public async Task<IActionResult> UpdateKokStatus(int bestellingId, int nieuweStatusId)
        {
            try
            {
                if (nieuweStatusId != 1 && nieuweStatusId != 2)
                {
                    return Json(new { success = false, message = "Ongeldige status" });
                }

                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                {
                    return Json(new { success = false, message = "Bestelling niet gevonden" });
                }

                bestelling.StatusId = nieuweStatusId;
                _unitOfWork.Bestellingen.Update(bestelling);
                await _unitOfWork.SaveChangesAsync();

                var statusNaam = nieuweStatusId == 1 ? "In Behandeling" : "Klaar";
                return Json(new { success = true, message = $"Status bijgewerkt naar: {statusNaam}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }


        [HttpPost]
        [Authorize(Roles = "Kok")]
        public async Task<IActionResult> UpdateGroepStatus(DateTime tijdstip, int reservatieId, int nieuweStatusId)
        {
            try
            {
                if (nieuweStatusId != 1 && nieuweStatusId != 2)
                {
                    return Json(new { success = false, message = "Ongeldige status" });
                }

                // Haal alle bestellingen in de groep op
                var alleBestellingen = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();
                
                var groepBestellingen = alleBestellingen
                    .Where(b => b.TijdstipBestelling == tijdstip 
                             && b.ReservatieId == reservatieId 
                             && b.Product?.Categorie?.TypeId == 2)
                    .ToList();

                if (!groepBestellingen.Any())
                {
                    return Json(new { success = false, message = "Geen bestellingen gevonden in deze groep" });
                }

                // Update alle bestellingen in de groep
                foreach (var bestelling in groepBestellingen)
                {
                    bestelling.StatusId = nieuweStatusId;
                    _unitOfWork.Bestellingen.Update(bestelling);
                }

                await _unitOfWork.SaveChangesAsync();

                var statusNaam = nieuweStatusId == 1 ? "In Behandeling" : "Klaar";
                return Json(new { 
                    success = true, 
                    message = $"{groepBestellingen.Count} bestelling(en) bijgewerkt naar: {statusNaam}" 
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }
    }
}
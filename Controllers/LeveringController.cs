using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    public class LeveringController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public LeveringController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// GET: Levering/KokBestellingen
        /// Toon alle eten-bestellingen met status "Besteld" (StatusId = 5)
        /// </summary>
        [Authorize(Roles = "Kok")]  // ✅ GEFIXED: "Kok" ipv "KOK"
        public async Task<IActionResult> KokBestellingen()
        {
            try
            {
                var alleBestellingen = await _unitOfWork.Bestellingen.GetAllAsync();

                var etenBestellingen = alleBestellingen
                    .Where(b => b.Product.Categorie.TypeId == 2 && b.StatusId == 5)
                    .OrderBy(b => b.TijdstipBestelling)
                    .ToList();

                var viewModel = new List<KokBestellingViewModel>();

                foreach (var bestelling in etenBestellingen)
                {
                    viewModel.Add(new KokBestellingViewModel
                    {
                        Id = bestelling.Id,
                        ProductNaam = bestelling.Product.Naam ?? "Onbekend",
                        Aantal = bestelling.Aantal,
                        Opmerking = bestelling.Opmerking,
                        TijdstipBestelling = bestelling.TijdstipBestelling ?? DateTime.Now,
                        ReservatieId = bestelling.ReservatieId,
                        TafelNummer = "TBD"
                    });
                }

                return View("~/Views/Levering/KokBestellingen.cshtml", viewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden bestellingen: {ex.Message}";
                return View("~/Views/Levering/KokBestellingen.cshtml", new List<KokBestellingViewModel>());
            }
        }

        /// <summary>
        /// POST: Levering/UpdateKokStatus
        /// Update status naar "In Behandeling" (1) of "Klaar" (2)
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Kok")]  // ✅ GEFIXED: "Kok" ipv "KOK"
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
    }
}
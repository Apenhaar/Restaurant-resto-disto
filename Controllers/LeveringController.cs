using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.ViewModels;
using AutoMapper;

namespace Restaurant.Controllers
{
    public class LeveringController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public LeveringController(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        [Authorize(Roles = "Kok")]
        public async Task<IActionResult> KokBestellingen()
        {
            try
            {
                // Haal alle eten-bestellingen op (alle statussen)
                var alleBestellingen = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();

                var etenBestellingen = alleBestellingen
                    .Where(b => b.Product?.Categorie?.TypeId == 2) // ✅ Alleen eten
                    .OrderBy(b => b.TijdstipBestelling)
                    .ToList();

                // Map naar individuele ViewModels
                var bestellingViewModels = _mapper.Map<List<KokBestellingViewModel>>(etenBestellingen);

                // ✅ Groepeer per tijdstip + reservatie
                var gegroepeerd = bestellingViewModels
                    .GroupBy(b => new { b.TijdstipBestelling, b.ReservatieId })
                    .Select(g => new KokBestellingGroepViewModel
                    {
                        TijdstipBestelling = g.Key.TijdstipBestelling,
                        ReservatieId = g.Key.ReservatieId,
                        TafelNummer = g.First().TafelNummer,
                        Items = g.ToList()
                    })
                    .OrderBy(g => g.TijdstipBestelling)
                    .ToList();

                // ✅ Split in actieve (Besteld + In Behandeling) en klare groepen
                var overzichtViewModel = new KokBestellingenOverzichtViewModel
                {
                    ActieveGroepen = gegroepeerd
                        .Where(g => g.Items.Any(i => i.StatusId == 5 || i.StatusId == 1))
                        .ToList(),

                    KlareGroepen = gegroepeerd
                        .Where(g => g.AlleKlaar)
                        .ToList()
                };

                return View("~/Views/Levering/KokBestellingen.cshtml", overzichtViewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden bestellingen: {ex.Message}";
                return View("~/Views/Levering/KokBestellingen.cshtml", new KokBestellingenOverzichtViewModel());
            }
        }

        [HttpPost]
        [Authorize(Roles = "Kok")]
        public async Task<IActionResult> UpdateKokStatus(int bestellingId, int nieuweStatusId)
        {
            try
            {
                // Valideer statusId (1 = In Behandeling, 2 = Klaar)
                if (nieuweStatusId != 1 && nieuweStatusId != 2)
                {
                    return Json(new { success = false, message = "Ongeldige status" });
                }

                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                {
                    return Json(new { success = false, message = "Bestelling niet gevonden" });
                }

                // ✅ Valideer status transitie
                // Alleen toegestaan: Besteld (5) → In Behandeling (1) → Klaar (2)
                // NIET toegestaan: Klaar (2) → In Behandeling (1)
                if (bestelling.StatusId == 2 && nieuweStatusId == 1)
                {
                    return Json(new { success = false, message = "Kan niet terug naar 'In Behandeling' vanuit 'Klaar'" });
                }

                // Valideer dat alleen geldige overgangen worden gemaakt
                if (bestelling.StatusId == 5 && nieuweStatusId != 1)
                {
                    return Json(new { success = false, message = "Van 'Besteld' kan alleen naar 'In Behandeling'" });
                }

                if (bestelling.StatusId == 1 && nieuweStatusId != 2)
                {
                    return Json(new { success = false, message = "Van 'In Behandeling' kan alleen naar 'Klaar'" });
                }

                // Update status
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
                // Valideer statusId (1 = In Behandeling, 2 = Klaar)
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

                // ✅ Valideer status transitie voor de hele groep
                var alleStatussen = groepBestellingen.Select(b => b.StatusId).Distinct().ToList();

                // Als we naar "In Behandeling" willen, moeten ALLE items "Besteld" zijn
                if (nieuweStatusId == 1 && !groepBestellingen.All(b => b.StatusId == 5))
                {
                    return Json(new { success = false, message = "Alleen groepen met status 'Besteld' kunnen naar 'In Behandeling'" });
                }

                // Als we naar "Klaar" willen, moeten ALLE items "In Behandeling" zijn
                if (nieuweStatusId == 2 && !groepBestellingen.All(b => b.StatusId == 1))
                {
                    return Json(new { success = false, message = "Alleen groepen met status 'In Behandeling' kunnen naar 'Klaar'" });
                }

                // Update alle bestellingen in de groep
                foreach (var bestelling in groepBestellingen)
                {
                    bestelling.StatusId = nieuweStatusId;
                    _unitOfWork.Bestellingen.Update(bestelling);
                }

                await _unitOfWork.SaveChangesAsync();

                var statusNaam = nieuweStatusId == 1 ? "In Behandeling" : "Klaar";
                return Json(new
                {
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
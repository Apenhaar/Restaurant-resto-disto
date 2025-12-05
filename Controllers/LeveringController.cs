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

        // ✅ KOK BESTELLINGEN OVERZICHT (aangepast)
        [Authorize(Roles = "Kok")]
        public async Task<IActionResult> KokBestellingen()
        {
            try
            {
                var alleBestellingen = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();

                // ✅ AANGEPAST: Filter op TypeId 2, 3, 4 (alle eetbare items)
                var etenBestellingen = alleBestellingen
                    .Where(b => b.Product?.Categorie?.TypeId != null
                             && (b.Product.Categorie.TypeId == 2
                                 || b.Product.Categorie.TypeId == 3
                                 || b.Product.Categorie.TypeId == 4)
                             && b.StatusId != 3) // Niet geleverd
                    .OrderBy(b => b.TijdstipBestelling)
                    .ToList();

                var bestellingViewModels = _mapper.Map<List<KokBestellingViewModel>>(etenBestellingen);

                // ✅ Groepeer in controller
                var alleGroepen = bestellingViewModels
                    .GroupBy(b => new { b.TijdstipBestelling, b.ReservatieId })
                    .Select(g => new KokBestellingGroepViewModel
                    {
                        TijdstipBestelling = g.Key.TijdstipBestelling,
                        ReservatieId = g.Key.ReservatieId,
                        TafelNummer = g.First().TafelNummer, // ✅ Nu dynamisch uit mapping
                        Items = g.ToList()
                    })
                    .OrderBy(g => g.TijdstipBestelling)
                    .ToList();

                // ✅ Split in Actieve en Klare groepen
                var overzichtViewModel = new KokBestellingenOverzichtViewModel
                {
                    ActieveGroepen = alleGroepen.Where(g => !g.AlleKlaar).ToList(),
                    KlareGroepen = alleGroepen.Where(g => g.AlleKlaar).ToList()
                };

                return View("~/Views/Levering/KokBestellingen.cshtml", overzichtViewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden bestellingen: {ex.Message}";
                return View("~/Views/Levering/KokBestellingen.cshtml", new KokBestellingenOverzichtViewModel());
            }
        }

        // ✅ NIEUW: OBER BESTELLINGEN OVERZICHT
        [Authorize(Roles = "Ober")]
        public async Task<IActionResult> OberBestellingen()
        {
            try
            {
                // Haal alle bestellingen op (eten + drinken)
                var alleBestellingen = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();

                // Map naar ViewModels
                var bestellingViewModels = _mapper.Map<List<OberBestellingViewModel>>(alleBestellingen);

                // Groepeer per tijdstip + reservatie
                var alleGroepen = bestellingViewModels
                    .GroupBy(b => new { b.TijdstipBestelling, b.ReservatieId })
                    .Select(g => new OberBestellingGroepViewModel
                    {
                        TijdstipBestelling = g.Key.TijdstipBestelling,
                        ReservatieId = g.Key.ReservatieId,
                        TafelNummer = alleBestellingen
                            .FirstOrDefault(b => b.ReservatieId == g.Key.ReservatieId)?
                            .Reservatie?.Tafellijsten?.Any() == true
                                ? string.Join(", ", alleBestellingen
                                    .First(b => b.ReservatieId == g.Key.ReservatieId)
                                    .Reservatie.Tafellijsten
                                    .Select(tl => tl.Tafel.TafelNummer))
                                : "Geen tafel",

                        // ✅ AANGEPAST: Split eten (TypeId 2, 3, 4) en drinken (TypeId 1)
                        EtenItems = g.Where(x => x.TypeId == 2 || x.TypeId == 3 || x.TypeId == 4).ToList(),
                        DrinkenItems = g.Where(x => x.TypeId == 1).ToList()
                    })
                    .OrderBy(g => g.TijdstipBestelling)
                    .ToList();

                // ✅ Split in actieve en geleverde groepen
                var overzichtViewModel = new OberBestellingenOverzichtViewModel
                {
                    ActieveGroepen = alleGroepen.Where(g => !g.AllesGeleverd).ToList(),
                    GeleverdeGroepen = alleGroepen.Where(g => g.AllesGeleverd).ToList()
                };

                return View("~/Views/Levering/OberBestellingen.cshtml", overzichtViewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden bestellingen: {ex.Message}";
                return View("~/Views/Levering/OberBestellingen.cshtml", new OberBestellingenOverzichtViewModel());
            }
        }

        // ✅ NIEUW: UPDATE ETEN STATUS (alleen Klaar → Geleverd)
        [HttpPost]
        [Authorize(Roles = "Ober")]
        public async Task<IActionResult> UpdateEtenStatus(DateTime tijdstip, int reservatieId)
        {
            try
            {
                var alleBestellingen = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();

                // ✅ AANGEPAST: Filter op TypeId 2, 3, 4
                var etenBestellingen = alleBestellingen
                    .Where(b => b.TijdstipBestelling == tijdstip
                             && b.ReservatieId == reservatieId
                             && b.Product?.Categorie?.TypeId != null
                             && (b.Product.Categorie.TypeId == 2
                                 || b.Product.Categorie.TypeId == 3
                                 || b.Product.Categorie.TypeId == 4)
                             && b.StatusId != 4) // ✅ Negeer geannuleerde items
                    .ToList();

                if (!etenBestellingen.Any())
                {
                    return Json(new { success = false, message = "Geen actieve eten bestellingen gevonden" });
                }

                // Valideer: alle items moeten "Klaar" (2) zijn
                if (!etenBestellingen.All(b => b.StatusId == 2))
                {
                    return Json(new { success = false, message = "Alleen gerechten met status 'Klaar' kunnen geleverd worden" });
                }

                // Update naar "Geleverd" (3)
                foreach (var bestelling in etenBestellingen)
                {
                    bestelling.StatusId = 3;
                    _unitOfWork.Bestellingen.Update(bestelling);
                }

                await _unitOfWork.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = $"{etenBestellingen.Count} gerecht(en) geleverd"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }

        // ✅ NIEUW: UPDATE DRINKEN STATUS (Besteld → In Behandeling → Klaar → Geleverd)
        [HttpPost]
        [Authorize(Roles = "Ober")]
        public async Task<IActionResult> UpdateDrinkenStatus(DateTime tijdstip, int reservatieId, int nieuweStatusId)
        {
            try
            {
                // Valideer statusId (1 = In Behandeling, 2 = Klaar, 3 = Geleverd)
                if (nieuweStatusId != 1 && nieuweStatusId != 2 && nieuweStatusId != 3)
                {
                    return Json(new { success = false, message = "Ongeldige status" });
                }

                var alleBestellingen = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();

                var drinkenBestellingen = alleBestellingen
                    .Where(b => b.TijdstipBestelling == tijdstip
                             && b.ReservatieId == reservatieId
                             && b.Product?.Categorie?.TypeId == 1
                             && b.StatusId != 4) // ✅ Negeer geannuleerde items
                    .ToList();

                if (!drinkenBestellingen.Any())
                {
                    return Json(new { success = false, message = "Geen actieve drinken bestellingen gevonden" });
                }

                // Valideer status transitie (alleen voor niet-geannuleerde items)
                var huidigeStatussen = drinkenBestellingen.Select(b => b.StatusId).Distinct().ToList();

                // Van Besteld (5) → alleen naar In Behandeling (1)
                if (huidigeStatussen.All(s => s == 5) && nieuweStatusId != 1)
                {
                    return Json(new { success = false, message = "Van 'Besteld' kan alleen naar 'In Behandeling'" });
                }

                // Van In Behandeling (1) → alleen naar Klaar (2)
                if (huidigeStatussen.All(s => s == 1) && nieuweStatusId != 2)
                {
                    return Json(new { success = false, message = "Van 'In Behandeling' kan alleen naar 'Klaar'" });
                }

                // Van Klaar (2) → alleen naar Geleverd (3)
                if (huidigeStatussen.All(s => s == 2) && nieuweStatusId != 3)
                {
                    return Json(new { success = false, message = "Van 'Klaar' kan alleen naar 'Geleverd'" });
                }

                // Update status (alleen niet-geannuleerde items)
                foreach (var bestelling in drinkenBestellingen)
                {
                    bestelling.StatusId = nieuweStatusId;
                    _unitOfWork.Bestellingen.Update(bestelling);
                }

                await _unitOfWork.SaveChangesAsync();

                var statusNaam = nieuweStatusId == 1 ? "In Behandeling" :
                                nieuweStatusId == 2 ? "Klaar" : "Geleverd";

                return Json(new
                {
                    success = true,
                    message = $"{drinkenBestellingen.Count} drank(en) bijgewerkt naar: {statusNaam}"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }

        // ✅ BESTAANDE KOK UPDATE METHODE (blijft ongewijzigd)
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

        // ✅ NIEUW: GROEP STATUS UPDATE (aangepast)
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

                var alleBestellingen = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();

                // ✅ AANGEPAST: Filter op TypeId 2, 3, 4
                var groepBestellingen = alleBestellingen
                    .Where(b => b.TijdstipBestelling == tijdstip
                             && b.ReservatieId == reservatieId
                             && b.Product?.Categorie?.TypeId != null
                             && (b.Product.Categorie.TypeId == 2
                                 || b.Product.Categorie.TypeId == 3
                                 || b.Product.Categorie.TypeId == 4)
                             && b.StatusId != 4) // ✅ Negeer geannuleerde items
                    .ToList();

                if (!groepBestellingen.Any())
                {
                    return Json(new { success = false, message = "Geen actieve bestellingen gevonden in deze groep" });
                }

                if (nieuweStatusId == 1 && groepBestellingen.Any(b => b.StatusId == 2))
                {
                    return Json(new { success = false, message = "Kan niet terug naar 'In Behandeling' als items al 'Klaar' zijn" });
                }

                foreach (var bestelling in groepBestellingen)
                {
                    if (bestelling.StatusId == 2 && nieuweStatusId == 1)
                    {
                        continue;
                    }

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

        // DASHBOARD voor Ober
        [Authorize(Roles = "Ober")]
        public IActionResult Dashboard()
        {
            return View("~/Views/Levering/Dashboard.cshtml");
        }

        // ✅ ANNULEER ETEN ITEM (Alleen KOK)
        [HttpPost]
        [Authorize(Roles = "Kok")]
        public async Task<IActionResult> AnnuleerItem(int bestellingId)
        {
            try
            {
                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                {
                    return Json(new { success = false, message = "Bestelling niet gevonden" });
                }

                // ✅ AANGEPAST: Check of het eten is (TypeId 2, 3, 4)
                var bestellingMetDetails = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();
                var volledigeBestelling = bestellingMetDetails.FirstOrDefault(b => b.Id == bestellingId);

                var typeId = volledigeBestelling?.Product?.Categorie?.TypeId;
                if (typeId == null || (typeId != 2 && typeId != 3 && typeId != 4))
                {
                    return Json(new { success = false, message = "Kok kan alleen gerechten annuleren" });
                }

                // Check of item al geannuleerd is
                if (bestelling.StatusId == 4)
                {
                    return Json(new { success = false, message = "Gerecht is al geannuleerd" });
                }

                // Update naar "Geannuleerd" (4)
                bestelling.StatusId = 4;
                _unitOfWork.Bestellingen.Update(bestelling);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "Gerecht geannuleerd" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }

        // ✅ ANNULEER DRINKEN ITEM (Alleen OBER)
        [HttpPost]
        [Authorize(Roles = "Ober")]
        public async Task<IActionResult> AnnuleerDrinkenItem(int bestellingId)
        {
            try
            {
                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                {
                    return Json(new { success = false, message = "Bestelling niet gevonden" });
                }

                // Check of het drinken is (TypeId 1)
                var bestellingMetDetails = await _unitOfWork.Bestellingen.GetAlleBestellingenMetDetailsAsync();
                var volledigeBestelling = bestellingMetDetails.FirstOrDefault(b => b.Id == bestellingId);

                if (volledigeBestelling?.Product?.Categorie?.TypeId != 1)
                {
                    return Json(new { success = false, message = "Ober kan alleen dranken annuleren" });
                }

                // Check of item al geannuleerd is
                if (bestelling.StatusId == 4)
                {
                    return Json(new { success = false, message = "Drank is al geannuleerd" });
                }

                // Update naar "Geannuleerd" (4)
                bestelling.StatusId = 4;
                _unitOfWork.Bestellingen.Update(bestelling);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "Drank geannuleerd" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }
    }
}
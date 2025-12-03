using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;
using System.Text;
using AutoMapper; // ✅ TOEGEVOEGD

namespace Restaurant.Controllers
{
    public class BestellingController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<CustomUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly IMapper _mapper; // ✅ TOEGEVOEGD

        public BestellingController(
            IUnitOfWork unitOfWork,
            UserManager<CustomUser> userManager,
            IEmailService emailService,
            IMapper mapper) // ✅ TOEGEVOEGD
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _emailService = emailService;
            _mapper = mapper; // ✅ TOEGEVOEGD
        }

        // ✅ DASHBOARD VOOR KOK
        [Authorize(Roles = "Kok")]
        public IActionResult Dashboard()
        {
            // Zoekt automatisch de view: Views/Bestelling/Dashboard.cshtml
            return View();
        }

        // Helper: Haal actieve reservatie ID op (alleen niet-betaalde reservaties)
        private async Task<int?> GetActieveReservatieIdAsync()
        {
            // Check session eerst
            var sessionReservatieId = HttpContext.Session.GetInt32("ReservatieId");
            if (sessionReservatieId.HasValue)
            {
                // ✅ Valideer of deze reservatie nog steeds geldig is (niet betaald)
                var sesReservatie = await _unitOfWork.Reservaties.GetByIdAsync(sessionReservatieId.Value);
                if (sesReservatie != null && !sesReservatie.Betaald && sesReservatie.Datum >= DateTime.Today)
                {
                    return sessionReservatieId.Value;
                }
                else
                {
                    // Session reservatie is niet meer geldig → verwijder uit session
                    HttpContext.Session.Remove("ReservatieId");
                    HttpContext.Session.Remove("Winkelmandje"); // ✅ Leeg ook het winkelmandje
                }
            }

            // Als niet in session, zoek op basis van ingelogde gebruiker
            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    // ✅ Haal ALLEEN niet-betaalde reservaties van vandaag of toekomst
                    var reservaties = await _unitOfWork.Reservaties.GetReservatiesVoorKlantAsync(user.Id);
                    var actieveReservatie = reservaties
                        .Where(r => r.Datum >= DateTime.Today && !r.Betaald) // ✅ Filter op Betaald == false
                        .OrderBy(r => r.Datum)
                        .ThenBy(r => r.TijdSlotId) // ✅ GEFIXED: Sorteer op TijdSlotId (int) ipv Tijdslot object
                        .FirstOrDefault();

                    if (actieveReservatie != null)
                    {
                        HttpContext.Session.SetInt32("ReservatieId", actieveReservatie.Id);
                        return actieveReservatie.Id;
                    }
                }
            }

            return null; // Geen actieve (onbetaalde) reservatie
        }

        // GET: Bestellen pagina (toont menu met bestelknoppen)
        public async Task<IActionResult> Bestellen()
        {
            var reservatieId = await GetActieveReservatieIdAsync();
            if (!reservatieId.HasValue)
            {
                TempData["Error"] = "Je hebt geen actieve reservatie. Maak eerst een reservatie aan.";
                return RedirectToAction("Create", "Reservatie");
            }

            // ✅ Haal alle eetbare items op (TypeId 2, 3, 4)
            var eten = await _unitOfWork.Producten.GetProductenPerTypeIdsAsync(new List<int> { 2, 3, 4 });
            var drinken = await _unitOfWork.Producten.GetProductenPerTypeAsync(1);

            var viewModel = new MenuViewModel
            {
                EtenProducten = MapProductenNaarViewModel(eten),
                DrinkenProducten = MapProductenNaarViewModel(drinken)
            };

            return View("~/Views/Bestelling/Bestellen.cshtml", viewModel);
        }

        // POST: Voeg toe aan winkelmandje (LOKAAL - nog niet naar DB)
        [HttpPost]
        public async Task<IActionResult> VoegToe(int productId, int aantal = 1)
        {
            try
            {
                var reservatieId = await GetActieveReservatieIdAsync();
                if (!reservatieId.HasValue)
                {
                    return Json(new { success = false, message = "Geen actieve reservatie gevonden." });
                }

                var product = await _unitOfWork.Producten.GetProductMetDetailsAsync(productId);
                if (product == null)
                {
                    return Json(new { success = false, message = "Product niet gevonden" });
                }

                var winkelmandje = GetWinkelmandjeVanSession();
                var bestaandItem = winkelmandje.FirstOrDefault(w => w.ProductId == productId);

                if (bestaandItem != null)
                {
                    bestaandItem.Aantal += aantal;
                }
                else
                {
                    // ✅ GEBRUIK AUTOMAPPER
                    var nieuwItem = _mapper.Map<WinkelmandjeItem>(product);
                    nieuwItem.Aantal = aantal;
                    nieuwItem.Prijs = BerekenHuidigePrijs(product);
                    winkelmandje.Add(nieuwItem);
                }

                SlaWinkelmandjeOpInSession(winkelmandje);

                return Json(new { success = true, message = $"{product.Naam} toegevoegd aan winkelmandje!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Er ging iets mis: " + ex.Message });
            }
        }

        // GET: Haal winkelmandje op (AJAX)
        [HttpGet]
        public IActionResult GetWinkelmandje()
        {
            try
            {
                var winkelmandje = GetWinkelmandjeVanSession();

                // ✅ GEBRUIK AUTOMAPPER
                var viewModel = _mapper.Map<List<WinkelmandjeItemViewModel>>(winkelmandje);

                return Json(new { success = true, winkelmandje = viewModel });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Update aantal in winkelmandje (AJAX)
        [HttpPost]
        public IActionResult UpdateWinkelmandje(int productId, int aantal)
        {
            try
            {
                var winkelmandje = GetWinkelmandjeVanSession();
                var item = winkelmandje.FirstOrDefault(w => w.ProductId == productId);

                if (item == null)
                    return Json(new { success = false, message = "Item niet gevonden" });

                if (aantal <= 0)
                {
                    winkelmandje.Remove(item);
                }
                else
                {
                    item.Aantal = aantal;
                }

                SlaWinkelmandjeOpInSession(winkelmandje);
                return Json(new { success = true, message = "Winkelmandje bijgewerkt" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Verwijder item uit winkelmandje (AJAX)
        [HttpPost]
        public IActionResult VerwijderUitWinkelmandje(int productId)
        {
            try
            {
                var winkelmandje = GetWinkelmandjeVanSession();
                var item = winkelmandje.FirstOrDefault(w => w.ProductId == productId);

                if (item != null)
                {
                    winkelmandje.Remove(item);
                    SlaWinkelmandjeOpInSession(winkelmandje);
                }

                return Json(new { success = true, message = "Item verwijderd" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Bevestig bestelling (winkelmandje → DB met status "Besteld")
        [HttpPost]
        public async Task<IActionResult> BevestigBestelling(string? opmerking)
        {
            try
            {
                var reservatieId = await GetActieveReservatieIdAsync();
                if (!reservatieId.HasValue)
                {
                    return Json(new { success = false, message = "Geen actieve reservatie gevonden." });
                }

                var winkelmandje = GetWinkelmandjeVanSession();
                if (!winkelmandje.Any())
                {
                    return Json(new { success = false, message = "Winkelmandje is leeg" });
                }

                // ✅ Voeg alle items toe aan database met status "Besteld" (StatusId = 5)
                var tijdstip = DateTime.Now;
                foreach (var item in winkelmandje)
                {
                    var bestelling = new Bestelling
                    {
                        ReservatieId = reservatieId.Value,
                        ProductId = item.ProductId,
                        Aantal = item.Aantal,
                        Opmerking = opmerking,
                        StatusId = 5,
                        TijdstipBestelling = tijdstip
                    };
                    await _unitOfWork.Bestellingen.AddAsync(bestelling);
                }

                await _unitOfWork.SaveChangesAsync();

                // Leeg winkelmandje
                HttpContext.Session.Remove("Winkelmandje");

                return Json(new { success = true, message = "Bestelling geplaatst!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Er ging iets mis: " + ex.Message });
            }
        }

        // GET: Haal alle bestellingen op voor overzicht tab (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetAlleBestellingen()
        {
            try
            {
                var reservatieId = await GetActieveReservatieIdAsync();
                if (!reservatieId.HasValue)
                {
                    return Json(new { success = false, message = "Geen actieve reservatie gevonden." });
                }

                // Check of reservatie al betaald is
                var reservatie = await _unitOfWork.Reservaties.GetByIdAsync(reservatieId.Value);
                if (reservatie?.Betaald == true)
                {
                    return Json(new
                    {
                        success = true,
                        bestellingen = new List<object>(),
                        isBetaald = true
                    });
                }

                var bestellingen = await _unitOfWork.Bestellingen
                    .GetBestellingenVoorReservatieAsync(reservatieId.Value);

                // ✅ STAP 1: Groepeer eerst IN MEMORY
                var groepenRaw = bestellingen
                    .GroupBy(b => new
                    {
                        Tijdstip = b.TijdstipBestelling,
                        StatusNaam = b.Status.Naam
                    })
                    .ToList(); // ✅ Materialiseer ALLE groepen naar geheugen

                // ✅ STAP 2: Bouw het resultaat MET AutoMapper
                var gegroepeerd = new List<object>();

                foreach (var groep in groepenRaw)
                {
                    // Map de items met AutoMapper
                    var items = _mapper.Map<List<BestellingItemViewModel>>(groep.ToList());

                    // Vul prijzen in (na mapping)
                    decimal groepTotaal = 0;
                    foreach (var item in items)
                    {
                        var bestelling = groep.First(b => b.Id == item.Id);
                        item.Prijs = BerekenHuidigePrijs(bestelling.Product);
                        item.Totaal = item.Aantal * item.Prijs;

                        // ✅ Tel alleen niet-geannuleerde items mee in het totaal
                        if (bestelling.StatusId != 4) // 4 = Geannuleerd
                        {
                            groepTotaal += item.Totaal;
                        }
                    }

                    // Voeg groep toe aan resultaat
                    gegroepeerd.Add(new
                    {
                        tijdstip = groep.Key.Tijdstip,
                        statusNaam = groep.Key.StatusNaam,
                        kanAanpassen = groep.Key.StatusNaam == "Besteld",
                        items = items,
                        totaal = groepTotaal
                    });
                }

                // Sorteer op tijdstip (nieuwste eerst)
                var gesorteerd = gegroepeerd.OrderByDescending(g =>
                {
                    var prop = g.GetType().GetProperty("tijdstip");
                    return (DateTime?)prop?.GetValue(g);
                }).ToList();

                return Json(new { success = true, bestellingen = gesorteerd, isBetaald = false });
            }
            catch (Exception ex)
            {
                // ✅ Log de exception voor debugging
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }

        // POST: Update aantal van bestaande bestelling (alleen "Besteld")
        [HttpPost]
        public async Task<IActionResult> UpdateBestelling(int bestellingId, int aantal)
        {
            try
            {
                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                    return Json(new { success = false, message = "Bestelling niet gevonden" });

                var status = await _unitOfWork.Statussen.GetByIdAsync(bestelling.StatusId);
                if (status?.Naam != "Besteld")
                    return Json(new { success = false, message = "Kan alleen bestellingen 'Besteld' aanpassen" });

                if (aantal <= 0)
                {
                    _unitOfWork.Bestellingen.Delete(bestelling);
                }
                else
                {
                    bestelling.Aantal = aantal;
                    _unitOfWork.Bestellingen.Update(bestelling);
                }

                await _unitOfWork.SaveChangesAsync();
                return Json(new { success = true, message = "Bestelling bijgewerkt" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Verwijder bestelling (alleen "Besteld")
        [HttpPost]
        public async Task<IActionResult> VerwijderBestelling(int bestellingId)
        {
            try
            {
                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                    return Json(new { success = false, message = "Bestelling niet gevonden" });

                var status = await _unitOfWork.Statussen.GetByIdAsync(bestelling.StatusId);
                if (status?.Id != 5)
                    return Json(new { success = false, message = "Kan alleen bestellingen 'Besteld' verwijderen" });

                _unitOfWork.Bestellingen.Delete(bestelling);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "Bestelling verwijderd" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Volledig bestellingsoverzicht (MijnBestellingen pagina)
        public async Task<IActionResult> MijnBestellingen()
        {
            var reservatieId = await GetActieveReservatieIdAsync();
            if (!reservatieId.HasValue)
            {
                TempData["Error"] = "Geen actieve reservatie gevonden.";
                return RedirectToAction("Create", "Reservatie");
            }

            var bestellingen = await _unitOfWork.Bestellingen
                .GetBestellingenVoorReservatieAsync(reservatieId.Value);

            // ✅ GEBRUIK AUTOMAPPER (basis mapping)
            var viewModel = _mapper.Map<List<BestellingOverzichtViewModel>>(bestellingen);

            // ✅ Vul alleen prijzen manueel in (na mapping)
            foreach (var vm in viewModel)
            {
                var bestelling = bestellingen.First(b => b.Id == vm.Id);
                vm.Prijs = BerekenHuidigePrijs(bestelling.Product);
            }

            return View("~/Views/Bestelling/BestellingOverzicht.cshtml", viewModel);
        }

        // Helper: Round tijdstip naar nearest 5 minuten
        private DateTime RoundToNearest5Minutes(DateTime dt)
        {
            var rounded = new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, (dt.Minute / 5) * 5, 0);
            return rounded;
        }

        // Helper: Haal winkelmandje uit session
        private List<WinkelmandjeItem> GetWinkelmandjeVanSession()
        {
            var json = HttpContext.Session.GetString("Winkelmandje");
            if (string.IsNullOrEmpty(json))
                return new List<WinkelmandjeItem>();

            return System.Text.Json.JsonSerializer.Deserialize<List<WinkelmandjeItem>>(json)
                   ?? new List<WinkelmandjeItem>();
        }

        // Helper: Sla winkelmandje op in session
        private void SlaWinkelmandjeOpInSession(List<WinkelmandjeItem> winkelmandje)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(winkelmandje);
            HttpContext.Session.SetString("Winkelmandje", json);
        }

        // Helper: Map producten naar viewmodel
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

        // Helper: Bereken huidige prijs
        private decimal BerekenHuidigePrijs(Product product)
        {
            return product.PrijsProducten
                .Where(pp => pp.DatumVanaf <= DateTime.Now)
                .OrderByDescending(pp => pp.DatumVanaf)
                .Select(pp => pp.Prijs)
                .FirstOrDefault();
        }

        // POST: Verwerk betaling
        [HttpPost]
        public async Task<IActionResult> VerwerkBetaling()
        {
            try
            {
                var reservatieId = await GetActieveReservatieIdAsync();
                if (!reservatieId.HasValue)
                {
                    return Json(new { success = false, message = "Geen actieve reservatie gevonden." });
                }

                var reservatie = await _unitOfWork.Reservaties.GetByIdAsync(reservatieId.Value);
                if (reservatie != null)
                {
                    reservatie.Betaald = true;
                    _unitOfWork.Reservaties.Update(reservatie);
                    await _unitOfWork.SaveChangesAsync();

                    // Verstuur factuur mail
                    var (onderwerp, body) = await BouwFactuurMailAsync(reservatieId.Value);
                    if (!string.IsNullOrEmpty(onderwerp) && !string.IsNullOrEmpty(body))
                    {
                        var htmlBody = System.Web.HttpUtility.HtmlEncode(body).Replace("\n", "<br/>");

                        var mailResult = await _emailService.SendAsync(
                            reservatie.CustomUser.Email,
                            onderwerp,
                            htmlBody
                        );

                        if (mailResult.IsSuccess)
                        {
                            Console.WriteLine($"✅ Factuur mail verstuurd naar {reservatie.CustomUser.Email}");
                        }
                        else
                        {
                            Console.WriteLine($"⚠️ Mail versturen mislukt: {mailResult.ErrorMessage}");
                        }
                    }

                    // Clear sessions
                    HttpContext.Session.Remove("ReservatieId");
                    HttpContext.Session.Remove("Winkelmandje");
                }

                return Json(new
                {
                    success = true,
                    message = "Betaling verwerkt!",
                    redirectUrl = Url.Action("HomePage", "Home")
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Er ging iets mis: " + ex.Message });
            }
        }

        // Helper: Bouw factuur mail
        private async Task<(string onderwerp, string body)> BouwFactuurMailAsync(int reservatieId)
        {
            try
            {
                var mailTemplate = await _unitOfWork.Mails.GetByIdAsync(6);
                if (mailTemplate == null)
                {
                    Console.WriteLine("⚠️ Mail template 6 niet gevonden!");
                    return (null, null);
                }

                var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatieId);
                if (reservatie == null)
                {
                    Console.WriteLine("⚠️ Reservatie niet gevonden!");
                    return (null, null);
                }

                if (reservatie.CustomUser == null)
                {
                    Console.WriteLine("⚠️ CustomUser niet geladen!");
                    return (null, null);
                }

                var bestellingen = await _unitOfWork.Bestellingen.GetBestellingenVoorReservatieAsync(reservatieId);

                // ✅ Filter geannuleerde items uit
                var actieveBestellingen = bestellingen.Where(b => b.StatusId != 4).ToList();

                if (!actieveBestellingen.Any())
                {
                    Console.WriteLine("⚠️ Geen actieve bestellingen gevonden!");
                    return (null, null);
                }

                // ✅ Haal tafelnummers op
                var tafelIds = await _unitOfWork.Tafels.GetToegewezenTafelIdsAsync(reservatieId);
                string tafelNummers = "Geen tafel";
                if (tafelIds.Any())
                {
                    var tafels = await _unitOfWork.Tafels.GetByIdsAsync(tafelIds);
                    tafelNummers = string.Join(", ", tafels.Select(t => t.TafelNummer));
                }

                var bestellingItems = new StringBuilder();
                decimal totaalBedrag = 0;

                foreach (var bestelling in actieveBestellingen)
                {
                    var prijs = BerekenHuidigePrijs(bestelling.Product);
                    var subtotaal = bestelling.Aantal * prijs;
                    totaalBedrag += subtotaal;

                    bestellingItems.AppendLine($"• {bestelling.Product.Naam}");
                    bestellingItems.AppendLine($"  Aantal: {bestelling.Aantal}x");
                    bestellingItems.AppendLine($"  Prijs per stuk: € {prijs:F2}");
                    bestellingItems.AppendLine($"  Subtotaal: € {subtotaal:F2}");

                    // ✅ Optioneel: toon opmerking indien aanwezig
                    if (!string.IsNullOrWhiteSpace(bestelling.Opmerking))
                    {
                        bestellingItems.AppendLine($"  Opmerking: {bestelling.Opmerking}");
                    }

                    bestellingItems.AppendLine();
                }

                var onderwerp = mailTemplate.Onderwerp
                    .Replace("[VOORNAAM]", reservatie.CustomUser.Voornaam ?? "")
                    .Replace("[ACHTERNAAM]", reservatie.CustomUser.Achternaam ?? "")
                    .Replace("[RESERVATIE_ID]", $"#{reservatie.Id}");

                var body = mailTemplate.Body
                    .Replace("[VOORNAAM]", reservatie.CustomUser.Voornaam ?? "")
                    .Replace("[ACHTERNAAM]", reservatie.CustomUser.Achternaam ?? "")
                    .Replace("[RESERVATIE_ID]", $"#{reservatie.Id}")
                    .Replace("[DATUM]", reservatie.Datum.ToString("dd-MM-yyyy"))
                    .Replace("[TIJD]", reservatie.Tijdslot?.Naam ?? "TBD")
                    .Replace("[AANTAL_PERSONEN]", reservatie.AantalPersonen.ToString())
                    .Replace("[TAFEL]", tafelNummers)
                    .Replace("[BESTELLING_ITEMS]", bestellingItems.ToString().TrimEnd())
                    .Replace("[TOTAAL_BEDRAG]", totaalBedrag.ToString("F2"))
                    .Replace("[CONTACT_EMAIL]", "info@restodisto.be")
                    .Replace("[CONTACT_TELEFOON]", "+32 123 45 67 89")
                    .Replace("[NAAM]", "Resto Disto")
                    .Replace("[RESTAURANT_ADRES]", "Stationsstraat 1, 2440 Geel")
                    .Replace("[RESTAURANT_EMAIL]", "info@restodisto.be")
                    .Replace("[RESTAURANT_TELEFOON]", "+32 123 45 67 89");

                Console.WriteLine("✅ Factuur mail opgebouwd!");
                return (onderwerp, body);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Fout bij bouwen factuur: {ex.Message}");
                return (null, null);
            }
        }

        // POST: Update opmerking in winkelmandje (AJAX)
        [HttpPost]
        public IActionResult UpdateOpmerkingWinkelmandje(int productId, string opmerking)
        {
            try
            {
                var winkelmandje = GetWinkelmandjeVanSession();
                var item = winkelmandje.FirstOrDefault(w => w.ProductId == productId);

                if (item == null)
                    return Json(new { success = false, message = "Item niet gevonden" });

                item.Opmerking = opmerking;
                SlaWinkelmandjeOpInSession(winkelmandje);

                return Json(new { success = true, message = "Opmerking bijgewerkt" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        //KOK CRUD SCHERM
        [Authorize(Roles = "Kok")]
        public async Task<IActionResult> KokBestellingen()
        {
            try
            {
                // Haal alle bestellingen op
                var alleBestellingen = await _unitOfWork.Bestellingen.GetAllAsync();

                // Filter: alleen eten (TypeId = 2) + status "Besteld" (StatusId = 5)
                var etenBestellingen = alleBestellingen
                    .Where(b => b.Product.Categorie.TypeId == 2 && b.StatusId == 5)
                    .OrderBy(b => b.TijdstipBestelling)
                    .ToList();

                // Map naar ViewModel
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
                        TafelNummer = "TBD" // Later uit te breiden met Tafel logica
                    });
                }

                return View("~/Views/Bestelling/KokBestellingen.cshtml", viewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden bestellingen: {ex.Message}";
                return View("~/Views/Bestelling/KokBestellingen.cshtml", new List<KokBestellingViewModel>());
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
        public async Task<IActionResult> MarkeerOnbeschikbaar(int bestellingId)
        {
            try
            {
                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                {
                    return Json(new { success = false, message = "Bestelling niet gevonden" });
                }

                // Verwijder bestelling uit database
                _unitOfWork.Bestellingen.Delete(bestelling);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "Bestelling verwijderd (ingredient onbeschikbaar)" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }
    }

    // ❌ VERWIJDERD: WinkelmandjeItem class (staat nu in Models/WinkelmandjeItem.cs)
}
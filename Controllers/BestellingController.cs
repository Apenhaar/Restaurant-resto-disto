using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;
using System.Text;

namespace Restaurant.Controllers
{
    public class BestellingController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<CustomUser> _userManager;
        private readonly IEmailService _emailService; // 🆕

        public BestellingController(
            IUnitOfWork unitOfWork,
            UserManager<CustomUser> userManager,
            IEmailService emailService) // 🆕
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _emailService = emailService; // 🆕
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

            var eten = await _unitOfWork.Producten.GetProductenPerTypeAsync(2);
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

                // Haal winkelmandje uit session
                var winkelmandje = GetWinkelmandjeVanSession();

                // Check of product al in winkelmandje
                var bestaandItem = winkelmandje.FirstOrDefault(w => w.ProductId == productId);
                if (bestaandItem != null)
                {
                    bestaandItem.Aantal += aantal;
                }
                else
                {
                    winkelmandje.Add(new WinkelmandjeItem
                    {
                        ProductId = productId,
                        ProductNaam = product.Naam,
                        Aantal = aantal,
                        Prijs = BerekenHuidigePrijs(product)
                    });
                }

                // Sla op in session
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

                var viewModel = winkelmandje.Select(w => new
                {
                    productId = w.ProductId,
                    productNaam = w.ProductNaam,
                    aantal = w.Aantal,
                    prijs = w.Prijs,
                    totaal = w.Aantal * w.Prijs,
                    opmerking = w.Opmerking // ✅ Opmerking toevoegen
                }).ToList();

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
                        Opmerking = opmerking, // ✅ Dezelfde opmerking voor alle items in deze bestelling
                        StatusId = 5, // "Besteld"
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

        // 🆕 GET: Haal alle bestellingen op voor overzicht tab (AJAX)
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

                // ✅ Check of reservatie al betaald is
                var reservatie = await _unitOfWork.Reservaties.GetByIdAsync(reservatieId.Value);
                if (reservatie?.Betaald == true)
                {
                    // Als betaald → toon lege lijst met bedankbericht
                    return Json(new
                    {
                        success = true,
                        bestellingen = new List<object>(),
                        isBetaald = true
                    });
                }

                var bestellingen = await _unitOfWork.Bestellingen
                    .GetBestellingenVoorReservatieAsync(reservatieId.Value);

                // Groepeer per tijdstip (per 5 minuten)
                var gegroepeerd = bestellingen
                    .GroupBy(b => new
                    {
                        //Tijdstip = RoundToNearest5Minutes(b.TijdstipBestelling ?? DateTime.Now),
                        Tijdstip = b.TijdstipBestelling,
                        StatusNaam = b.Status.Naam
                    })
                    .Select(g => new
                    {
                        tijdstip = g.Key.Tijdstip,
                        statusNaam = g.Key.StatusNaam,
                        kanAanpassen = g.Key.StatusNaam == "Besteld", // ✅ Aangepast
                        items = g.Select(b => new
                        {
                            id = b.Id,
                            productNaam = b.Product.Naam,
                            aantal = b.Aantal,
                            prijs = BerekenHuidigePrijs(b.Product),
                            totaal = b.Aantal * BerekenHuidigePrijs(b.Product),
                            opmerking = b.Opmerking // ✅ Opmerking toevoegen
                        }).ToList(),
                        totaal = g.Sum(b => b.Aantal * BerekenHuidigePrijs(b.Product))
                    })
                    .OrderByDescending(g => g.tijdstip)
                    .ToList();

                return Json(new { success = true, bestellingen = gegroepeerd, isBetaald = false });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // 🆕 POST: Update aantal van bestaande bestelling (alleen "Besteld")
        [HttpPost]
        public async Task<IActionResult> UpdateBestelling(int bestellingId, int aantal)
        {
            try
            {
                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                    return Json(new { success = false, message = "Bestelling niet gevonden" });

                // Check of bestelling "Besteld" is
                var status = await _unitOfWork.Statussen.GetByIdAsync(bestelling.StatusId);
                if (status?.Naam != "Besteld") // ✅ Aangepast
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

        // 🆕 POST: Verwijder bestelling (alleen "Besteld")
        [HttpPost]
        public async Task<IActionResult> VerwijderBestelling(int bestellingId)
        {
            try
            {
                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                    return Json(new { success = false, message = "Bestelling niet gevonden" });

                // Check of bestelling "Besteld" is
                var status = await _unitOfWork.Statussen.GetByIdAsync(bestelling.StatusId);
                if (status?.Id != 5)
                    return Json(new { success = false, message = "Kan alleen bestellingen 'Besteld' verwijderen" }); // ✅ Aangepast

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

            var viewModel = bestellingen.Select(b => new BestellingOverzichtViewModel
            {
                Id = b.Id,
                ProductId = b.ProductId,
                ProductNaam = b.Product.Naam,
                CategorieNaam = b.Product.Categorie.Naam,
                TypeNaam = b.Product.Categorie.Type.Naam,
                Aantal = b.Aantal,
                Prijs = BerekenHuidigePrijs(b.Product),
                Opmerking = b.Opmerking,
                TijdstipBestelling = b.TijdstipBestelling ?? DateTime.Now,
                StatusNaam = b.Status.Naam
            }).ToList();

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
            var viewModels = new List<ProductViewModel>();

            foreach (var product in producten)
            {
                viewModels.Add(new ProductViewModel
                {
                    Id = product.Id,
                    Naam = product.Naam,
                    Beschrijving = product.Beschrijving,
                    AllergenenInfo = product.AllergenenInfo,
                    CategorieNaam = product.Categorie.Naam,
                    TypeNaam = product.Categorie.Type.Naam,
                    HuidigePrijs = BerekenHuidigePrijs(product),
                    IsSuggestie = product.IsSuggestie
                });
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

                    // 🆕 Verstuur factuur mail
                    var (onderwerp, body) = await BouwFactuurMailAsync(reservatieId.Value);
                    if (!string.IsNullOrEmpty(onderwerp) && !string.IsNullOrEmpty(body))
                    {
                        // Converteer plain text naar HTML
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
                // Haal mail template op (Id 6 = FactuurBestelling)
                var mailTemplate = await _unitOfWork.Mails.GetByIdAsync(6);
                if (mailTemplate == null)
                {
                    Console.WriteLine("⚠️ Mail template 6 niet gevonden!");
                    return (null, null);
                }

                // ✅ Haal reservatie op MET CustomUser en Tijdslot
                var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatieId);
                if (reservatie == null)
                {
                    Console.WriteLine("⚠️ Reservatie niet gevonden!");
                    return (null, null);
                }

                // ✅ Extra null check voor CustomUser
                if (reservatie.CustomUser == null)
                {
                    Console.WriteLine("⚠️ CustomUser niet geladen!");
                    return (null, null);
                }

                // Haal bestellingen op
                var bestellingen = await _unitOfWork.Bestellingen.GetBestellingenVoorReservatieAsync(reservatieId);
                if (!bestellingen.Any())
                {
                    Console.WriteLine("⚠️ Geen bestellingen gevonden!");
                    return (null, null);
                }

                // Bouw bestelling items - VERTICALE LAYOUT
                var bestellingItems = new StringBuilder();
                decimal totaalBedrag = 0;

                foreach (var bestelling in bestellingen)
                {
                    var prijs = BerekenHuidigePrijs(bestelling.Product);
                    var subtotaal = bestelling.Aantal * prijs;
                    totaalBedrag += subtotaal;

                    bestellingItems.AppendLine($"• {bestelling.Product.Naam}");
                    bestellingItems.AppendLine($"  Aantal: {bestelling.Aantal}x");
                    bestellingItems.AppendLine($"  Prijs per stuk: € {prijs:F2}");
                    bestellingItems.AppendLine($"  Subtotaal: € {subtotaal:F2}");
                    bestellingItems.AppendLine(); // Lege regel tussen items
                }

                // Vervang placeholders in onderwerp
                var onderwerp = mailTemplate.Onderwerp
                    .Replace("[VOORNAAM]", reservatie.CustomUser.Voornaam ?? "")
                    .Replace("[ACHTERNAAM]", reservatie.CustomUser.Achternaam ?? "")
                    .Replace("[RESERVATIE_ID]", $"#{reservatie.Id}");

                // Vervang placeholders in body
                var body = mailTemplate.Body
                    .Replace("[VOORNAAM]", reservatie.CustomUser.Voornaam ?? "")
                    .Replace("[ACHTERNAAM]", reservatie.CustomUser.Achternaam ?? "")
                    .Replace("[RESERVATIE_ID]", $"#{reservatie.Id}")
                    .Replace("[DATUM]", reservatie.Datum.ToString("dd-MM-yyyy"))
                    .Replace("[TIJD]", reservatie.Tijdslot?.Naam ?? "TBD")
                    .Replace("[AANTAL_PERSONEN]", reservatie.AantalPersonen.ToString())
                    .Replace("[TAFEL]", "TBD")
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

        // 🆕 POST: Update opmerking in winkelmandje (AJAX)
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
    }

    // Helper class voor winkelmandje in session
    public class WinkelmandjeItem
    {
        public int ProductId { get; set; }
        public string ProductNaam { get; set; }
        public int Aantal { get; set; }
        public decimal Prijs { get; set; }
        public string? Opmerking { get; set; } // ✅ Nieuw veld
    }
}
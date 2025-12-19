using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Restaurant.Data.UnitOfWork;
using Restaurant.ViewModels;
using Restaurant.Models;
using AutoMapper;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Zaalverantwoordelijke")]
    public class AfrekenController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly IMapper _mapper;

        public AfrekenController(
            IUnitOfWork unitOfWork,
            IEmailService emailService,
            IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _mapper = mapper;
        }

        // GET: Overzicht van alle tafels met openstaande rekeningen
        public async Task<IActionResult> TafelOverzicht()
        {
            try
            {
                var reservaties = await _unitOfWork.Reservaties.GetAllAsync();

                // ✅ AANGEPAST: Alle niet-betaalde reservaties waar klant aanwezig is
                // (Geen datum filter - toon ALLE openstaande rekeningen)
                var openReservaties = reservaties
                    .Where(r => !r.Betaald && r.IsAanwezig)
                    .OrderBy(r => r.Datum) // ✅ Sorteer op datum (oudste eerst)
                    .ThenBy(r => r.TijdSlotId)
                    .ToList();

                var tafelOverzichtList = new List<TafelAfrekenViewModel>();

                foreach (var res in openReservaties)
                {
                    try
                    {
                        var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(res.Id);
                        if (reservatie == null) continue;

                        var tafelIds = await _unitOfWork.Tafels.GetToegewezenTafelIdsAsync(reservatie.Id);
                        var tafels = await _unitOfWork.Tafels.GetByIdsAsync(tafelIds);
                        var tafelNummers = tafels.Any()
                            ? string.Join(", ", tafels.Select(t => t.TafelNummer))
                            : "Geen tafel";

                        var bestellingen = await _unitOfWork.Bestellingen
                            .GetBestellingenVoorReservatieAsync(reservatie.Id);

                        var geleverdeBestellingen = bestellingen
                            .Where(b => b.StatusId == 3)
                            .ToList();

                        if (!geleverdeBestellingen.Any()) continue;

                        decimal totaal = 0;
                        foreach (var bestelling in geleverdeBestellingen)
                        {
                            var prijs = BerekenHuidigePrijs(bestelling.Product);
                            totaal += bestelling.Aantal * prijs;
                        }

                        tafelOverzichtList.Add(new TafelAfrekenViewModel
                        {
                            ReservatieId = reservatie.Id,
                            TafelNummers = tafelNummers,
                            KlantNaam = $"{reservatie.CustomUser?.Voornaam ?? "Onbekend"} {reservatie.CustomUser?.Achternaam ?? ""}",
                            AantalPersonen = reservatie.AantalPersonen,
                            TotaalBedrag = totaal,
                            AantalBestellingen = geleverdeBestellingen.Count
                        });
                    }
                    catch (Exception innerEx)
                    {
                        Console.WriteLine($"Fout bij verwerken reservatie {res.Id}: {innerEx.Message}");
                    }
                }

                // ✅ Gebruik expliciet pad naar Tafel folder
                return View("~/Views/Tafel/TafelOverzicht.cshtml", tafelOverzichtList);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden overzicht: {ex.Message}";
                return View("~/Views/Tafel/TafelOverzicht.cshtml", new List<TafelAfrekenViewModel>());
            }
        }

        // GET: Factuur voor specifieke reservatie
        public async Task<IActionResult> Factuur(int reservatieId)
        {
            try
            {
                var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatieId);
                if (reservatie == null || reservatie.Betaald)
                {
                    TempData["Error"] = "Reservatie niet gevonden of al betaald.";
                    return RedirectToAction(nameof(TafelOverzicht));
                }

                var tafelIds = await _unitOfWork.Tafels.GetToegewezenTafelIdsAsync(reservatieId);
                var tafels = await _unitOfWork.Tafels.GetByIdsAsync(tafelIds);
                var tafelNummers = tafels.Any()
                    ? string.Join(", ", tafels.Select(t => t.TafelNummer))
                    : "Geen tafel";

                var bestellingen = await _unitOfWork.Bestellingen
                    .GetBestellingenVoorReservatieAsync(reservatieId);

                var geleverdeBestellingen = bestellingen
                    .Where(b => b.StatusId == 3)
                    .ToList();

                var factuurItems = new List<FactuurItemViewModel>();
                decimal totaalBedrag = 0;

                foreach (var bestelling in geleverdeBestellingen)
                {
                    var prijs = BerekenHuidigePrijs(bestelling.Product);
                    var subtotaal = bestelling.Aantal * prijs;
                    totaalBedrag += subtotaal;

                    factuurItems.Add(new FactuurItemViewModel
                    {
                        BestellingId = bestelling.Id,
                        ProductNaam = bestelling.Product.Naam ?? "Onbekend",
                        Aantal = bestelling.Aantal,
                        PrijsPerStuk = prijs,
                        Subtotaal = subtotaal,
                        Opmerking = bestelling.Opmerking
                    });
                }

                var viewModel = new FactuurViewModel
                {
                    ReservatieId = reservatieId,
                    KlantNaam = $"{reservatie.CustomUser.Voornaam} {reservatie.CustomUser.Achternaam}",
                    TafelNummers = tafelNummers,
                    Datum = reservatie.Datum,
                    TijdslotNaam = reservatie.Tijdslot?.Naam ?? "TBD",
                    Items = factuurItems,
                    TotaalBedrag = totaalBedrag
                };

                // ✅ Gebruik expliciet pad naar Tafel folder
                return View("~/Views/Tafel/Factuur.cshtml", viewModel);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Fout bij laden factuur: {ex.Message}";
                return RedirectToAction(nameof(TafelOverzicht));
            }
        }

        // POST: Verwerk betaling (cash of kaart)
        [HttpPost]
        public async Task<IActionResult> VerwerkBetaling(int reservatieId, string betaalMethode)
        {
            try
            {
                // Validatie
                if (string.IsNullOrWhiteSpace(betaalMethode))
                {
                    return Json(new { success = false, message = "Betaalmethode is verplicht." });
                }

                if (betaalMethode != "cash" && betaalMethode != "kaart")
                {
                    return Json(new { success = false, message = "Ongeldige betaalmethode." });
                }

                // Haal reservatie op
                var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatieId);
                if (reservatie == null)
                {
                    return Json(new { success = false, message = "Reservatie niet gevonden." });
                }

                if (reservatie.Betaald)
                {
                    return Json(new { success = false, message = "Deze reservatie is al betaald." });
                }

                // Controleer of er geleverde bestellingen zijn
                var bestellingen = await _unitOfWork.Bestellingen
                    .GetBestellingenVoorReservatieAsync(reservatieId);

                var geleverdeBestellingen = bestellingen
                    .Where(b => b.StatusId == 3)
                    .ToList();

                if (!geleverdeBestellingen.Any())
                {
                    return Json(new { success = false, message = "Er zijn geen geleverde items om af te rekenen." });
                }

                // Update reservatie
                reservatie.Betaald = true;
                _unitOfWork.Reservaties.Update(reservatie);
                await _unitOfWork.SaveChangesAsync();

                // Verstuur factuurmail
                bool factuurMailSuccess = false;
                try
                {
                    var (factuurOnderwerp, factuurBody) = await BouwFactuurMailAsync(reservatieId);
                    if (!string.IsNullOrEmpty(factuurOnderwerp) && !string.IsNullOrEmpty(factuurBody))
                    {
                        var htmlBody = System.Web.HttpUtility.HtmlEncode(factuurBody).Replace("\n", "<br/>");

                        var mailResult = await _emailService.SendAsync(
                            reservatie.CustomUser.Email,
                            factuurOnderwerp,
                            htmlBody
                        );

                        factuurMailSuccess = mailResult.IsSuccess;

                        if (!mailResult.IsSuccess)
                        {
                            Console.WriteLine($"⚠️ Factuur mail mislukt: {mailResult.ErrorMessage}");
                        }
                    }
                }
                catch (Exception mailEx)
                {
                    Console.WriteLine($"⚠️ Factuur mail exceptie: {mailEx.Message}");
                }

                // ✅ Verstuur enquête mail
                bool enqueteMailSuccess = false;
                try
                {
                    var (enqueteOnderwerp, enqueteHtmlBody) = await BouwEnqueteMailAsync(reservatieId);
                    if (!string.IsNullOrEmpty(enqueteOnderwerp) && !string.IsNullOrEmpty(enqueteHtmlBody))
                    {
                        // ✅ GEEN EXTRA ENCODING - body is al HTML
                        var mailResult = await _emailService.SendAsync(
                            reservatie.CustomUser.Email,
                            enqueteOnderwerp,
                            enqueteHtmlBody // ✅ Direct de HTML body gebruiken
                        );

                        enqueteMailSuccess = mailResult.IsSuccess;

                        if (mailResult.IsSuccess)
                        {
                            Console.WriteLine($"✅ Enquête mail verstuurd naar {reservatie.CustomUser.Email}");
                        }
                        else
                        {
                            Console.WriteLine($"⚠️ Enquête mail mislukt: {mailResult.ErrorMessage}");
                        }
                    }
                }
                catch (Exception mailEx)
                {
                    Console.WriteLine($"⚠️ Enquête mail exceptie: {mailEx.Message}");
                }

                // Bepaal bericht op basis van mail status
                string message;
                if (factuurMailSuccess && enqueteMailSuccess)
                {
                    message = $"Betaling via {betaalMethode} voltooid! Factuur en enquête verstuurd.";
                }
                else if (factuurMailSuccess)
                {
                    message = $"Betaling via {betaalMethode} voltooid en factuur verstuurd. Enquête mail kon niet verzonden worden.";
                }
                else if (enqueteMailSuccess)
                {
                    message = $"Betaling via {betaalMethode} voltooid en enquête verstuurd. Factuur mail kon niet verzonden worden.";
                }
                else
                {
                    message = $"Betaling via {betaalMethode} voltooid, maar mails konden niet verzonden worden.";
                }

                return Json(new
                {
                    success = true,
                    message = message,
                    warning = !factuurMailSuccess || !enqueteMailSuccess
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Fout bij verwerken betaling: {ex.Message}\n{ex.StackTrace}");
                return Json(new { success = false, message = $"Fout bij verwerken betaling: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AnnuleerItem(int bestellingId)
        {
            try
            {
                var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
                if (bestelling == null)
                {
                    return Json(new { success = false, message = "Bestelling niet gevonden." });
                }

                if (bestelling.StatusId != 3)
                {
                    return Json(new { success = false, message = "Alleen geleverde items kunnen geannuleerd worden." });
                }

                bestelling.StatusId = 4;
                _unitOfWork.Bestellingen.Update(bestelling);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "Item geannuleerd." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Fout: {ex.Message}" });
            }
        }

        private decimal BerekenHuidigePrijs(Product product)
        {
            return product.PrijsProducten
                .Where(pp => pp.DatumVanaf <= DateTime.Now)
                .OrderByDescending(pp => pp.DatumVanaf)
                .Select(pp => pp.Prijs)
                .FirstOrDefault();
        }

        private async Task<(string onderwerp, string body)> BouwFactuurMailAsync(int reservatieId)
        {
            try
            {
                var mailTemplate = await _unitOfWork.Mails.GetByIdAsync(6);
                if (mailTemplate == null) return (null, null);

                var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatieId);
                if (reservatie == null || reservatie.CustomUser == null) return (null, null);

                var bestellingen = await _unitOfWork.Bestellingen.GetBestellingenVoorReservatieAsync(reservatieId);
                var actieveBestellingen = bestellingen.Where(b => b.StatusId == 3).ToList();

                if (!actieveBestellingen.Any()) return (null, null);

                var tafelIds = await _unitOfWork.Tafels.GetToegewezenTafelIdsAsync(reservatieId);
                string tafelNummers = "Geen tafel";
                if (tafelIds.Any())
                {
                    var tafels = await _unitOfWork.Tafels.GetByIdsAsync(tafelIds);
                    tafelNummers = string.Join(", ", tafels.Select(t => t.TafelNummer));
                }

                var bestellingItems = new System.Text.StringBuilder();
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
                    .Replace("[BESTELLING_ITEMS]", bestellingItems.ToString().TrimEnd())
                    .Replace("[TOTAAL_BEDRAG]", totaalBedrag.ToString("F2"))
                    .Replace("[CONTACT_EMAIL]", "info@restodisto.be")
                    .Replace("[CONTACT_TELEFOON]", "+32 123 45 67 89")
                    .Replace("[NAAM]", "Resto Disto")
                    .Replace("[RESTAURANT_ADRES]", "Stationsstraat 1, 2440 Geel")
                    .Replace("[RESTAURANT_EMAIL]", "info@restodisto.be")
                    .Replace("[RESTAURANT_TELEFOON]", "+32 123 45 67 89");

                return (onderwerp, body);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Fout bij bouwen factuur: {ex.Message}");
                return (null, null);
            }
        }

        // ✅ NIEUW: Bouw enquête mail (simpel, zonder token)
        private async Task<(string onderwerp, string body)> BouwEnqueteMailAsync(int reservatieId)
        {
            try
            {
                // Mail template ID 7 voor enquête
                var mailTemplate = await _unitOfWork.Mails.GetByIdAsync(7);
                if (mailTemplate == null)
                {
                    Console.WriteLine("⚠️ Mail template 7 (enquête) niet gevonden!");
                    return (null, null);
                }

                var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatieId);
                if (reservatie == null || reservatie.CustomUser == null)
                {
                    return (null, null);
                }

                // ✅ Bouw enquête URL
                var enqueteUrl = $"{Request.Scheme}://{Request.Host}/Enquete/Invullen";

                var onderwerp = mailTemplate.Onderwerp
                    .Replace("[VOORNAAM]", reservatie.CustomUser.Voornaam ?? "")
                    .Replace("[ACHTERNAAM]", reservatie.CustomUser.Achternaam ?? "");

                var body = mailTemplate.Body
                    .Replace("[VOORNAAM]", reservatie.CustomUser.Voornaam ?? "")
                    .Replace("[ACHTERNAAM]", reservatie.CustomUser.Achternaam ?? "")
                    .Replace("[RESERVATIE_ID]", $"#{reservatie.Id}")
                    .Replace("[DATUM]", reservatie.Datum.ToString("dd-MM-yyyy"))
                    .Replace("[TIJD]", reservatie.Tijdslot?.Naam ?? "TBD")
                    .Replace("[ENQUETE_LINK]", enqueteUrl) // ✅ Eerst URL tekst
                    .Replace("[RESTAURANT_NAAM]", "Resto Disto")
                    .Replace("[CONTACT_EMAIL]", "info@restodisto.be");

                // ✅ NIEUW: Maak klikbare HTML link
                // We encoderen eerst de hele body, dan vervangen we de plain URL door een <a> tag
                var htmlBody = System.Web.HttpUtility.HtmlEncode(body)
                    .Replace("\n", "<br/>") // Newlines naar <br/>
                    .Replace(System.Web.HttpUtility.HtmlEncode(enqueteUrl),
                             $"<a href=\"{enqueteUrl}\" style=\"color: #0d6efd; text-decoration: underline;\">{enqueteUrl}</a>");

                Console.WriteLine("✅ Enquête mail opgebouwd!");
                return (onderwerp, htmlBody); // ✅ Return HTML body in plaats van plain body
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Fout bij bouwen enquête mail: {ex.Message}");
                return (null, null);
            }
        }
    }
}
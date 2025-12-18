using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;
using System.Net;
using System.Text.RegularExpressions;

namespace Restaurant.Controllers
{
    [Authorize] // klant moet ingelogd zijn
    public class ReservatieController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IEmailService _mailService;
        UserManager<CustomUser> _userManager;
        public List<TijdslotViewModel>? Test_Tijdsloten { get; set; }

        public ReservatieController(IUnitOfWork unitOfWork,
            IMapper mapper,
            UserManager<CustomUser> userManager,
            IEmailService mailService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
            _mailService = mailService;
        }

        // Stap 1: Formulier
        public async Task<IActionResult> Create()
        {
            var tijdsloten = await _unitOfWork.Tijdsloten.GetAllAsync();

            var vm = new ReservatieViewModel
            {
                Datum = DateTime.Today,
                Tijdsloten = _mapper.Map<List<TijdslotViewModel>>(tijdsloten)
            };

            return View(vm);
        }

        // Stap 2: Beschikbaarheid checken
        [HttpPost]
        public async Task<IActionResult> Create(ReservatieViewModel vm)
        {
            var minPersonen = await _unitOfWork.Parameters.GetMinPersonenPerReservatie();
            var maxPersonen = await _unitOfWork.Parameters.GetMaxPersonenPerReservatie();
            var maxDagenVooruitReserveren = await _unitOfWork.Parameters.GetMaxDagenVooruitReserveren();

            if (vm.AantalPersonen < int.Parse(minPersonen.Waarde))
            {
                ModelState.AddModelError("AantalPersonen", $"Het minimum aantel personen voor een reservatie is {minPersonen.Waarde}");
            }
            else if (vm.AantalPersonen > int.Parse(maxPersonen.Waarde))
            {
                ModelState.AddModelError("AantalPersonen", $"Het maximaal aantel personen voor een reservatie is {maxPersonen.Waarde}");
            }

            if (vm.Datum.Date < DateTime.Today)
            {
                ModelState.AddModelError("Datum", "De gekozen datum ligt in het verleden.");
            }
            else if (vm.Datum.Date > DateTime.Now.AddDays(int.Parse(maxDagenVooruitReserveren.Waarde)))
            {
                ModelState.AddModelError("Datum", $"U kunt maximaal {maxDagenVooruitReserveren.Waarde} dagen vooraf reserveren.");
            }

            //Checken of reservatie weldegelijk mogelijk is!
            var tafels = await _unitOfWork
               .Tafels
               .GetActiveTafels();

            var reservatiesOpMoment = await _unitOfWork
                .Reservaties
                .GetReservatieByTimeslotAndDate(vm.TijdslotId, vm.Datum);

            //Simuleer toewijzing van tafels om te zien of er nog plek is
            foreach (var reservatie in reservatiesOpMoment)
            {
                if (reservatie.AantalPersonen > tafels.Max(t => t.AantalPersonen))
                {
                    int aantal1 = reservatie.AantalPersonen - tafels.Max(t => t.AantalPersonen);
                    int aantal2 = reservatie.AantalPersonen - aantal1;

                    var tempTafels1 = tafels.Where(t => t.MinAantalPersonen <= aantal1 &&
                    t.AantalPersonen >= aantal1 && t.Actief).ToList();

                    var tempTafels2 = tafels.Where(t => t.MinAantalPersonen <= aantal2 &&
                    t.AantalPersonen >= aantal2 && t.Actief && t != tempTafels1.First()).ToList();

                    int index1 = tafels.IndexOf(tempTafels1.First());
                    int index2 = tafels.IndexOf(tempTafels2.First());
                    tafels[index1].Actief = false;
                    tafels[index2].Actief = false;
                }
                else
                {
                    var tempTafels = tafels.Where(t => t.MinAantalPersonen <= reservatie.AantalPersonen &&
                    t.AantalPersonen >= reservatie.AantalPersonen && t.Actief).ToList();

                    int index = tafels.FindIndex(t => t.Id == tempTafels.First().Id);
                    tafels[index].Actief = false;
                }
            }
            if (ModelState.ErrorCount == 0)
            {
                //Check of er nog plek is voor de nieuwe reservatie
                if (vm.AantalPersonen > tafels.Max(t => t.AantalPersonen))
                {
                    int aantal1 = vm.AantalPersonen - tafels.Max(t => t.AantalPersonen);
                    int aantal2 = vm.AantalPersonen - aantal1;
                    var tempTafels1 = tafels.Where(t => t.MinAantalPersonen <= aantal1 &&
                    t.AantalPersonen >= aantal1 && t.Actief).ToList();
                    var tempTafels2 = tafels.Where(t => t.MinAantalPersonen <= aantal2 &&
                    t.AantalPersonen >= aantal2 && t.Actief && t != tempTafels1.First()).ToList();
                    if (tempTafels1.Count == 0 || tempTafels2.Count == 0)
                    {
                        ModelState.AddModelError("Beschikbaarheid", "Er is geen beschikbare plek voor deze reservatie");
                    }
                }
                else if (!tafels.Any(t => t.MinAantalPersonen <= vm.AantalPersonen &&
                    t.AantalPersonen >= vm.AantalPersonen && t.Actief))
                {
                    ModelState.AddModelError("Beschikbaarheid", "Er is geen beschikbare plek voor deze reservatie");
                }
            }
            if (ModelState.ErrorCount > 0)
            {
                if (ModelState.ContainsKey("Beschikbaarheid"))
                {
                    TempData["BeschikbaarheidError"] = ModelState["Beschikbaarheid"].Errors.First().ErrorMessage;
                }
                vm.Tijdsloten = await MapTijdslotenAsync();
                return View(vm);
            }

            vm.Tijdsloten = await MapTijdslotenAsync();
            return View("Confirm", vm);
        }

        public async Task<IActionResult> CheckAvailability(ReservatieViewModel vm)
        {
            vm.Tijdsloten = Test_Tijdsloten ?? await MapTijdslotenAsync();
            return View("Confirm", vm);
        }

        // Stap 3: Reservatie bevestigen
        [HttpPost]
        public async Task<IActionResult> Confirm(ReservatieViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                vm.Tijdsloten = await MapTijdslotenAsync();
                ModelState.AddModelError("", "Model state is niet valid.");
                return View(vm);
            }

            try
            {
                // Reservatie aanmaken
                var reservatie = new Reservatie
                {
                    TijdSlotId = vm.TijdslotId,
                    Opmerking = vm.Opmerking,
                    KlantId = GetUserId(),
                    Datum = vm.Datum,
                    AantalPersonen = vm.AantalPersonen,
                    Betaald = false,
                    IsAanwezig = false,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.Reservaties.AddAsync(reservatie);
                await _unitOfWork.SaveChangesAsync();

                // → Hier kan mailservice komen (optioneel)
                var currentUser = await _userManager.GetUserAsync(User);
                var recipient = currentUser?.Email;

                if (!string.IsNullOrWhiteSpace(recipient))
                {
                    // try to load a template named "BevestigingMail" from DB
                    var templates = await _unitOfWork.Mails.GetAllAsync();
                    var template = templates.FirstOrDefault(m => string.Equals(m.Naam, "BevestigingMail", StringComparison.OrdinalIgnoreCase));

                    var tijdslot = await _unitOfWork.Tijdsloten.GetByIdAsync(vm.TijdslotId);

                    string subject = template?.Onderwerp ?? "Bevestiging reservatie";
                    string body = template?.Body ?? $"Beste {currentUser?.Voornaam} {currentUser?.Achternaam},\n\nUw reservatie op {vm.Datum:dd/MM/yyyy} om {(tijdslot?.Naam ?? "")} voor {vm.AantalPersonen} personen is bevestigd.\n\nTot binnenkort!";

                    // replace placeholders if present
                    body = body
                        .Replace("[VOORNAAM]", currentUser?.Voornaam ?? "")
                        .Replace("[ACHTERNAAM]", currentUser?.Achternaam ?? "")
                        .Replace("[DATUM]", vm.Datum.ToString("dd/MM/yyyy"))
                        .Replace("[TIJD]", tijdslot?.Naam ?? "")
                        .Replace("[AANTAL]", vm.AantalPersonen.ToString());

                    // Normalize literal escaped sequences (e.g. '\n' coming from SQL)
                    body = NormalizeEscapedNewlines(body);

                    // Decide if template contains HTML (simple heuristic)
                    bool looksLikeHtml = Regex.IsMatch(body, "<[^>]+>");

                    string htmlBody;
                    if (looksLikeHtml)
                    {
                        // Send template HTML as-is (assumed safe/trusted)
                        htmlBody = body;
                    }
                    else
                    {
                        // HTML-encode the text, keep real newlines and preserve them in HTML via CSS pre-wrap
                        var encoded = WebUtility.HtmlEncode(body);
                        htmlBody = $"<div style=\"font-family:Segoe UI, Arial, sans-serif; line-height:1.4; white-space:pre-wrap\">{encoded}</div>";
                    }

                    var sendResult = await _mailService.SendAsync(recipient, subject, htmlBody);
                }
                return RedirectToAction("Success", new { id = reservatie.Id });
            }
            catch
            {
                ModelState.AddModelError("", "Er ging iets mis bij het opslaan.");
                vm.Tijdsloten = await MapTijdslotenAsync();
                return View("Confirm", vm);
            }
        }

        // Stap 4: Succespagina
        public async Task<IActionResult> Success(int id)
        {
            var reservatie = await _unitOfWork.Reservaties.GetByIdAsync(id);

            if (reservatie == null)
                return NotFound();

            var vm = _mapper.Map<ReservatieViewModel>(reservatie);
            vm.Tijdsloten = Test_Tijdsloten ?? await MapTijdslotenAsync();
            return View(vm);
        }

        // ------------------------
        //      PRIVATE METHODS
        // ------------------------

        private string GetUserId()
        {
            return _userManager.GetUserId(User);
        }

        private async Task<List<TijdslotViewModel>> MapTijdslotenAsync()
        {
            var tijdsloten = await _unitOfWork.Tijdsloten.GetAllAsync();
            return _mapper.Map<List<TijdslotViewModel>>(tijdsloten);
        }

        private static string NormalizeEscapedNewlines(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            // Convert sequences that are stored as two characters '\' and 'n' into real newlines
            input = input.Replace("\\r\\n", "\r\n")
                         .Replace("\\n", "\n")
                         .Replace("\\r", "\r");

            // Also handle double-escaped backslashes (e.g. "\\n")
            input = input.Replace("\\\\r\\\\n", "\r\n")
                         .Replace("\\\\n", "\n")
                         .Replace("\\\\r", "\r");

            // Normalize to CRLF
            input = input.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");

            return input;
        }
[Authorize(Roles = "Zaalverantwoordelijke,Eigenaar")]
        public async Task<IActionResult> Beheer(DateTime? datum, int? tijdslotId)
        {
            var vm = new ReservatieBeheerFilterViewModel
            {
                Datum = datum ?? DateTime.Today,
                TijdslotId = tijdslotId,
                Tijdsloten = await MapTijdslotenAsync()
            };
        
            if (tijdslotId.HasValue)
            {
                var reservaties = await _unitOfWork.Reservaties
                    .GetReservatieByTimeslotAndDate(tijdslotId.Value, vm.Datum.Value);
        
                vm.Reservaties = reservaties.Select(r => 
                {
                    var mapped = _mapper.Map<ReservatieBeheerViewModel>(r);
                    mapped.Tijdsloten = vm.Tijdsloten;
                    return mapped;
                }).ToList();
            }
        
            return View(vm);
        }
        
        [HttpGet]
        [Authorize(Roles = "Zaalverantwoordelijke,Eigenaar")]
        public async Task<IActionResult> Edit(int id)
        {
            var reservatie = await _unitOfWork.Reservaties.GetByIdAsync(id);
            if (reservatie == null)
                return NotFound();
        
            var vm = _mapper.Map<ReservatieBeheerViewModel>(reservatie);
            vm.Tijdsloten = await MapTijdslotenAsync();
        
            return PartialView("_ReservatieEditModal", vm);
        }
        
        [HttpPost]
        [Authorize(Roles = "Zaalverantwoordelijke,Eigenaar")]
        public async Task<IActionResult> Edit(ReservatieBeheerViewModel vm)
        {
            var minPersonen = await _unitOfWork.Parameters.GetMinPersonenPerReservatie();
            var maxPersonen = await _unitOfWork.Parameters.GetMaxPersonenPerReservatie();
        
            if (vm.AantalPersonen < int.Parse(minPersonen.Waarde))
            {
                return Json(new { success = false, message = $"Minimum aantal personen is {minPersonen.Waarde}" });
            }
        
            if (vm.AantalPersonen > int.Parse(maxPersonen.Waarde))
            {
                return Json(new { success = false, message = $"Maximum aantal personen is {maxPersonen.Waarde}" });
            }
        
            if (vm.Datum.Date < DateTime.Today)
            {
                return Json(new { success = false, message = "Datum kan niet in het verleden liggen" });
            }
        
            // Beschikbaarheidscheck (dezelfde logica als Create)
            var tafels = (await _unitOfWork.Tafels.GetActiveTafels()).ToList();
            var reservatiesOpMoment = (await _unitOfWork.Reservaties
                .GetReservatieByTimeslotAndDate(vm.TijdslotId, vm.Datum))
                .Where(r => r.Id != vm.Id) // Exclude current reservation
                .ToList();
        
            foreach (var reservatie in reservatiesOpMoment)
            {
                if (reservatie.AantalPersonen > tafels.Max(t => t.AantalPersonen))
                {
                    int aantal1 = reservatie.AantalPersonen - tafels.Max(t => t.AantalPersonen);
                    int aantal2 = reservatie.AantalPersonen - aantal1;
        
                    var tempTafels1 = tafels.Where(t => t.MinAantalPersonen <= aantal1 &&
                        t.AantalPersonen >= aantal1 && t.Actief).ToList();
                    var tempTafels2 = tafels.Where(t => t.MinAantalPersonen <= aantal2 &&
                        t.AantalPersonen >= aantal2 && t.Actief && t != tempTafels1.First()).ToList();
        
                    if (tempTafels1.Any() && tempTafels2.Any())
                    {
                        int index1 = tafels.IndexOf(tempTafels1.First());
                        int index2 = tafels.IndexOf(tempTafels2.First());
                        tafels[index1].Actief = false;
                        tafels[index2].Actief = false;
                    }
                }
                else
                {
                    var tempTafels = tafels.Where(t => t.MinAantalPersonen <= reservatie.AantalPersonen &&
                        t.AantalPersonen >= reservatie.AantalPersonen && t.Actief).ToList();
        
                    if (tempTafels.Any())
                    {
                        int index = tafels.FindIndex(t => t.Id == tempTafels.First().Id);
                        tafels[index].Actief = false;
                    }
                }
            }
        
            // Check nieuwe reservatie beschikbaarheid
            if (vm.AantalPersonen > tafels.Max(t => t.AantalPersonen))
            {
                int aantal1 = vm.AantalPersonen - tafels.Max(t => t.AantalPersonen);
                int aantal2 = vm.AantalPersonen - aantal1;
                var tempTafels1 = tafels.Where(t => t.MinAantalPersonen <= aantal1 &&
                    t.AantalPersonen >= aantal1 && t.Actief).ToList();
                var tempTafels2 = tafels.Where(t => t.MinAantalPersonen <= aantal2 &&
                    t.AantalPersonen >= aantal2 && t.Actief && !tempTafels1.Contains(t)).ToList();
        
                if (!tempTafels1.Any() || !tempTafels2.Any())
                {
                    return Json(new { success = false, message = "Geen beschikbare tafels voor dit aantal personen" });
                }
            }
            else if (!tafels.Any(t => t.MinAantalPersonen <= vm.AantalPersonen &&
                t.AantalPersonen >= vm.AantalPersonen && t.Actief))
            {
                return Json(new { success = false, message = "Geen beschikbare tafels voor dit aantal personen" });
            }
        
            // Update reservatie
            var bestaandeReservatie = await _unitOfWork.Reservaties.GetByIdAsync(vm.Id);
            if (bestaandeReservatie == null)
                return Json(new { success = false, message = "Reservatie niet gevonden" });
        
            bestaandeReservatie.Datum = vm.Datum;
            bestaandeReservatie.TijdSlotId = vm.TijdslotId;
            bestaandeReservatie.AantalPersonen = vm.AantalPersonen;
            bestaandeReservatie.Opmerking = vm.Opmerking;
        
            _unitOfWork.Reservaties.Update(bestaandeReservatie);
            await _unitOfWork.SaveChangesAsync();
        
            // Stuur mail
            var klant = await _userManager.FindByIdAsync(bestaandeReservatie.KlantId);
            if (klant?.Email != null)
            {
                var templates = await _unitOfWork.Mails.GetAllAsync();
                var template = templates.FirstOrDefault(m => 
                    string.Equals(m.Naam, "WijzigingReservatieMail", StringComparison.OrdinalIgnoreCase));
        
                var tijdslot = await _unitOfWork.Tijdsloten.GetByIdAsync(vm.TijdslotId);
        
                string subject = template?.Onderwerp ?? "Wijziging reservatie";
                string body = template?.Body ?? 
                    $"Beste {klant.Voornaam} {klant.Achternaam},\n\nUw reservatie is gewijzigd naar {vm.Datum:dd/MM/yyyy} om {tijdslot?.Naam} voor {vm.AantalPersonen} personen.\n\nTot binnenkort!";
        
                body = body
                    .Replace("[VOORNAAM]", klant.Voornaam ?? "")
                    .Replace("[ACHTERNAAM]", klant.Achternaam ?? "")
                    .Replace("[DATUM]", vm.Datum.ToString("dd/MM/yyyy"))
                    .Replace("[TIJD]", tijdslot?.Naam ?? "")
                    .Replace("[AANTAL]", vm.AantalPersonen.ToString());
        
                body = NormalizeEscapedNewlines(body);
        
                bool looksLikeHtml = Regex.IsMatch(body, "<[^>]+>");
                string htmlBody = looksLikeHtml ? body : 
                    $"<div style=\"font-family:Segoe UI, Arial, sans-serif; line-height:1.4; white-space:pre-wrap\">{WebUtility.HtmlEncode(body)}</div>";
        
                await _mailService.SendAsync(klant.Email, subject, htmlBody);
            }
        
            return Json(new { 
                success = true, 
                message = "Reservatie succesvol gewijzigd",
                redirectUrl = Url.Action("Beheer", new { datum = vm.Datum, tijdslotId = vm.TijdslotId })
            });
        }
        
    }
}
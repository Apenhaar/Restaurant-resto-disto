using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    [Authorize]
    public class EnqueteController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly UserManager<CustomUser> _userManager;

        public EnqueteController(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            UserManager<CustomUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
        }

        // GET: Enquête invullen
        public async Task<IActionResult> Invullen()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                TempData["Error"] = "Je moet ingelogd zijn om de enquête in te vullen.";
                return RedirectToAction("Login", "Account");
            }

            // ✅ Check if user is owner - redirect to management page
            if (User.IsInRole("Eigenaar"))
            {
                TempData["Info"] = "Als eigenaar kun je recensies beheren via het beheerportaal.";
                return RedirectToAction("Index", "RecensieBeheer");
            }

            var reservaties = await _unitOfWork.Reservaties.GetReservatiesVoorKlantAsync(user.Id);
            var recentsteReservatie = reservaties
                .Where(r => r.Betaald)
                .OrderByDescending(r => r.Datum)
                .FirstOrDefault();

            // ✅ Geen reservatie gevonden
            if (recentsteReservatie == null)
            {
                ViewBag.ShowNoReservationAlert = true;
                return View(new EnqueteViewModel());
            }

            // ✅ Enquête verlopen (2 weken na reservatiedatum)
            var verlooptOp = recentsteReservatie.Datum.AddDays(14);
            if (DateTime.Now > verlooptOp)
            {
                ViewBag.ShowExpiredAlert = true;
                ViewBag.VerlooptOp = verlooptOp;
                return View(new EnqueteViewModel());
            }

            var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(recentsteReservatie.Id);
            var viewModel = _mapper.Map<EnqueteViewModel>(reservatie);

            ViewBag.IsAlIngevuld = reservatie.EvaluatieAantalSterren.HasValue;

            return View(viewModel);
        }

        // POST: Enquête opslaan
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Opslaan(EnqueteViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Vul alle verplichte velden in." });
            }

            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Json(new { success = false, message = "Je moet ingelogd zijn." });
                }

                var reservatie = await _unitOfWork.Reservaties.GetByIdAsync(model.ReservatieId);
                if (reservatie == null || reservatie.KlantId != user.Id)
                {
                    return Json(new { success = false, message = "Deze reservatie behoort niet tot jouw account." });
                }

                // Controleer opnieuw of enquête niet verlopen is
                var verlooptOp = reservatie.Datum.AddDays(14);
                if (DateTime.Now > verlooptOp)
                {
                    return Json(new { success = false, message = "Deze enquête is verlopen.", expired = true });
                }

                // Update evaluatie
                reservatie.EvaluatieAantalSterren = model.AantalSterren;
                reservatie.EvaluatieOpmerkingen = model.Opmerkingen?.Trim();

                _unitOfWork.Reservaties.Update(reservatie);
                await _unitOfWork.SaveChangesAsync();

                return Json(new { success = true, message = "Bedankt voor je feedback!" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Fout bij opslaan enquête: {ex.Message}");
                return Json(new { success = false, message = "Er ging iets mis bij het opslaan van je review." });
            }
        }
    }
}
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    //[Authorize] // klant moet ingelogd zijn
    public class ReservatieController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public ReservatieController(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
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

            if (vm.AantalPersonen < int.Parse(minPersonen.Waarde))
            {
                ModelState.AddModelError("", $"Het minimum aantel personen voor een reservatie is {minPersonen.Waarde}");
                vm.Tijdsloten = await MapTijdslotenAsync();
                return View(vm);
            }
            else if (vm.AantalPersonen > int.Parse(maxPersonen.Waarde)){
                ModelState.AddModelError("", $"Het maximaal aantel personen voor een reservatie is {maxPersonen.Waarde}");
                vm.Tijdsloten = await MapTijdslotenAsync();
                return View(vm);
            }

            if (vm.Datum.Date < DateTime.Today)
            {
                ModelState.AddModelError("", "De gekozen datum ligt in het verleden.");
                vm.Tijdsloten = await MapTijdslotenAsync();
                return View(vm);
            }


            return RedirectToAction("CheckAvailability", vm);
        }

        public async Task<IActionResult> CheckAvailability(ReservatieViewModel vm)
        {
            var tafels = await _unitOfWork
                .Tafels
                .GetActiveTafels();

            var reservatiesOpMoment= await _unitOfWork
                .Reservaties
                .GetReservatieByTimeslotAndDate(vm.TijdslotId, vm.Datum);

            //Simuleer toewijzing van tafels om te zien of er nog plek is
            foreach(var reservatie in reservatiesOpMoment)
            {
                if(reservatie.AantalPersonen > tafels.Max(t => t.AantalPersonen))
                {
                    int aantal1 = reservatie.AantalPersonen - tafels.Max(t => t.AantalPersonen);
                    int aantal2 = reservatie.AantalPersonen - aantal1;

                    var tempTafels1 = tafels.Where(t => t.MinAantalPersonen <= aantal1 &&
                    t.AantalPersonen >= aantal1 && t.Actief).ToList();

                    var tempTafels2 = tafels.Where(t => t.MinAantalPersonen <= aantal2 &&
                    t.AantalPersonen >= aantal2 && t.Actief).ToList();

                    tafels[tempTafels1.First().Id].Actief = false;
                    tafels[tempTafels2.First().Id].Actief = false;
                }

                else
                {
                    var tempTafels = tafels.Where(t => t.MinAantalPersonen <= reservatie.AantalPersonen &&
                    t.AantalPersonen >= reservatie.AantalPersonen && t.Actief).ToList();

                    tafels[tempTafels.First().Id].Actief = false;
                }
            }

            //Check of er nog plek is voor de nieuwe reservatie
            if(vm.AantalPersonen > tafels.Max(t => t.AantalPersonen))
            {
                int aantal1 = vm.AantalPersonen - tafels.Max(t => t.AantalPersonen);
                int aantal2 = vm.AantalPersonen - aantal1;
                var tempTafels1 = tafels.Where(t => t.MinAantalPersonen <= aantal1 &&
                t.AantalPersonen >= aantal1 && t.Actief).ToList();
                var tempTafels2 = tafels.Where(t => t.MinAantalPersonen <= aantal2 &&
                t.AantalPersonen >= aantal2 && t.Actief).ToList();
                if (tempTafels1.Count == 0 || tempTafels2.Count == 0)
                {
                    ModelState.AddModelError("", "Er is geen beschikbare plek voor deze reservatie");
                    vm.Tijdsloten = await MapTijdslotenAsync();
                    return View("GeenTafels",vm);
                }
            }
            else if (!tafels.Any(t => t.MinAantalPersonen <= vm.AantalPersonen &&
                t.AantalPersonen >= vm.AantalPersonen && t.Actief))
            {
                ModelState.AddModelError("", "Er is geen beschikbare plek voor deze reservatie");
                vm.Tijdsloten = await MapTijdslotenAsync();
                return View("GeenTafels",vm);
            }

            vm.Tijdsloten = await MapTijdslotenAsync();
            return View("Confirm", vm);
        }

        // Stap 3: Reservatie bevestigen
        [HttpPost]
        public async Task<IActionResult> Confirm(ReservatieViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                vm.Tijdsloten = await MapTijdslotenAsync();
                return View(vm);
            }

            try
            {
                // Reservatie aanmaken
                var reservatie = new Reservatie
                {
                    Datum = vm.Datum,
                    TijdSlotId = vm.TijdslotId,
                    AantalPersonen = vm.AantalPersonen,
                    KlantId = GetUserId(),
                    Opmerking = vm.Opmerking,
                    IsAanwezig = false
                };

                await _unitOfWork.Reservaties.AddAsync(reservatie);
                await _unitOfWork.SaveChangesAsync();


                // → Hier kan mailservice komen (optioneel)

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

            return View(vm);
        }


        // ------------------------
        //      PRIVATE METHODS
        // ------------------------

        private string GetUserId()
        {
            return User.Claims.First(c => c.Type == "id").Value;
        }

        private async Task<List<TijdslotViewModel>> MapTijdslotenAsync()
        {
            var tijdsloten = await _unitOfWork.Tijdsloten.GetAllAsync();
            return _mapper.Map<List<TijdslotViewModel>>(tijdsloten);
        }
    }
}

using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;
using Microsoft.AspNetCore.Identity;

namespace Restaurant.Controllers
{
    //[Authorize] // klant moet ingelogd zijn
    public class ReservatieController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        UserManager<CustomUser> _userManager;
        public List<TijdslotViewModel>? Test_Tijdsloten { get; set; }

        public ReservatieController(IUnitOfWork unitOfWork, IMapper mapper, UserManager<CustomUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;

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
            else if (vm.AantalPersonen > int.Parse(maxPersonen.Waarde)){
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
    }
}

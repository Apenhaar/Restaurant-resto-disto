using Microsoft.AspNetCore.Mvc;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Eigenaar, Zaalverantwoordelijke")]
    public class TafelController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IEmailService _mailService;
        private UserManager<CustomUser> _userManager;

        public TafelController(IUnitOfWork unitOfWork,
            IMapper mapper,
            UserManager<CustomUser> userManager,
            IEmailService mailService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
            _mailService = mailService;
        }

        public async Task<IActionResult> Index(DateTime? datum, int? tijdslotId)
        {
            var geselecteerdeDatum = datum ?? DateTime.Today;
            var tijdsloten = await _unitOfWork.Tijdsloten.GetAllAsync();

            List<Reservatie> reservaties = new();

            if (tijdslotId.HasValue)
            {
                reservaties = await _unitOfWork.Reservaties
                    .GetReservatieByTimeslotAndDate(tijdslotId.Value, geselecteerdeDatum);

                // Eager load navigatie properties inclusief Tafellijsten
                foreach (var reservatie in reservaties)
                {
                    var res = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatie.Id);
                    if (res != null)
                    {
                        reservatie.CustomUser = res.CustomUser;
                        reservatie.Tijdslot = res.Tijdslot;
                    }
            
                    // Laad ook de tafellijsten voor de mapping
                    var tafelIds = await _unitOfWork.Tafels.GetToegewezenTafelIdsAsync(reservatie.Id);
                    reservatie.Tafellijsten = tafelIds.Select(id => new TafelLijst { TafelId = id }).ToList();
                }
            }

            var vm = new TafelViewModel
            {
                Datum = geselecteerdeDatum,
                TijdslotId = tijdslotId,
                Tijdsloten = _mapper.Map<List<TijdslotViewModel>>(tijdsloten),
                Reservaties = _mapper.Map<List<ReservatieCardViewModel>>(reservaties)
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> GetTafels(int reservatieId)
        {
            var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatieId);

            if (reservatie == null)
                return NotFound();

            var alleTafels = await _unitOfWork.Tafels.GetActiveTafels();
            var beschikbareTafels = await _unitOfWork.Tafels
                .GetAvailableTablesAsync(reservatie.Datum, reservatie.TijdSlotId, reservatie.AantalPersonen);
            var toegewezenTafels = await _unitOfWork.Tafels.GetToegewezenTafelIdsAsync(reservatieId);

            var tafelViewModels = _mapper.Map<List<TafelItemViewModel>>(alleTafels);

            foreach (var tafel in tafelViewModels)
            {
                tafel.IsGeselecteerd = toegewezenTafels.Contains(tafel.Id);
                tafel.IsBeschikbaar = beschikbareTafels.Any(t => t.Id == tafel.Id) || tafel.IsGeselecteerd;
            }

            var vm = new TafelSelectieViewModel
            {
                ReservatieId = reservatieId,
                KlantNaam = reservatie.CustomUser?.UserName ?? "Onbekend",
                AantalPersonen = reservatie.AantalPersonen,
                Tafels = tafelViewModels.OrderBy(t => t.TafelNummer).ToList()
            };

            return PartialView("_TafelSelectieModalV2", vm);
        }


        [HttpPost]
        public async Task<IActionResult> WijsTafelsToe(int reservatieId, List<int> tafelIds)
        {
            // Validatie: controleer of er tafels zijn geselecteerd
            if (tafelIds == null || !tafelIds.Any())
            {
                return Json(new { success = false, message = "Selecteer minimaal één tafel om toe te wijzen." });
            }

            // Haal reservatie op
            var reservatie = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatieId);
            if (reservatie == null)
            {
                return Json(new { success = false, message = "Reservatie niet gevonden." });
            }

            // Haal geselecteerde tafels op en bereken totale capaciteit
            var geselecteerdeTafels = await _unitOfWork.Tafels.GetByIdsAsync(tafelIds);
            var totaalCapaciteit = geselecteerdeTafels.Sum(t => t.AantalPersonen);

            // Validatie: controleer of capaciteit voldoende is
            if (totaalCapaciteit < reservatie.AantalPersonen)
            {
                return Json(new { 
                    success = false, 
                    message = $"De geselecteerde tafels hebben een totale capaciteit van {totaalCapaciteit} personen, maar er zijn {reservatie.AantalPersonen} personen gereserveerd." 
                });
            }

            var success = await _unitOfWork.Tafels.WijsTafelsAanReservatieToeAsync(reservatieId, tafelIds);

            if (!success)
            {
                return Json(new { success = false, message = "Er is een fout opgetreden bij het toewijzen van tafels." });
            }

            var redirectUrl = Url.Action(nameof(Index), new
            {
                datum = reservatie.Datum.ToString("yyyy-MM-dd"),
                tijdslotId = reservatie.TijdSlotId
            });

            return Json(new { 
                success = true, 
                message = "Tafels succesvol toegewezen!", 
                redirectUrl = redirectUrl 
            });
        }
        public IActionResult Dashboard()
        {
            return View("Dashboard");
        }
        
        [HttpPost]
        public async Task<IActionResult> ZetAanwezig(int reservatieId)
        {
            var success = await _unitOfWork.Reservaties.ZetReservatieAanwezigAsync(reservatieId);
    
            if (success)
            {
                return Json(new { success = true, message = "Klant is aanwezig gemarkeerd." });
            }
    
            return Json(new { success = false, message = "Er is een fout opgetreden." });
        }
        
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var tafel = await _unitOfWork.Tafels.GetByIdAsync(id);
                if (tafel == null)
                    return NotFound();

                _unitOfWork.Tafels.Delete(tafel);
                await _unitOfWork.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        [Authorize(Roles = "Eigenaar")]
        public async Task<IActionResult> BeheerV2()
        {
            var tafels = await _unitOfWork.Tafels.GetAllAsync();
            var viewModel = _mapper.Map<IEnumerable<TafelBeheerViewModelV2>>(tafels);
            return View(viewModel);
        }
        
        [Authorize(Roles = "Eigenaar")]
        [HttpPost]
        public async Task<IActionResult> CreateV2([FromBody] TafelBeheerViewModelV2 viewModel)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(viewModel.TafelNummer))
                {
                    return BadRequest(new { message = "Tafelnummer is verplicht." });
                }
        
                if (viewModel.AantalPersonen < 1 || viewModel.MinAantalPersonen < 1)
                {
                    return BadRequest(new { message = "Capaciteit en minimum aantal personen moeten minimaal 1 zijn." });
                }
        
                if (viewModel.MinAantalPersonen > viewModel.AantalPersonen)
                {
                    return BadRequest(new { message = "Minimum aantal personen kan niet groter zijn dan de capaciteit." });
                }
        
                if (await _unitOfWork.Tafels.TafelnummerExistsAsync(viewModel.TafelNummer))
                {
                    return BadRequest(new { message = $"Tafelnummer {viewModel.TafelNummer} bestaat al." });
                }
        
                var tafel = _mapper.Map<Tafel>(viewModel);
                tafel.Actief = viewModel.Actief;
                await _unitOfWork.Tafels.AddAsync(tafel);
                await _unitOfWork.SaveChangesAsync();
                
                var result = _mapper.Map<TafelBeheerViewModelV2>(tafel);
                return Ok(new { success = true, tafel = result });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Error: {ex.Message}" });
            }
        }
        
        [Authorize(Roles = "Eigenaar")]
        [HttpPost]
        public async Task<IActionResult> UpdateV2([FromBody] TafelBeheerViewModelV2 viewModel)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(viewModel.TafelNummer))
                {
                    return BadRequest(new { message = "Tafelnummer is verplicht." });
                }
        
                if (viewModel.AantalPersonen < 1 || viewModel.MinAantalPersonen < 1)
                {
                    return BadRequest(new { message = "Capaciteit en minimum aantal personen moeten minimaal 1 zijn." });
                }
        
                if (viewModel.MinAantalPersonen > viewModel.AantalPersonen)
                {
                    return BadRequest(new { message = "Minimum aantal personen kan niet groter zijn dan de capaciteit." });
                }
        
                var tafel = await _unitOfWork.Tafels.GetByIdAsync(viewModel.Id);
                if (tafel == null)
                    return NotFound(new { message = "Tafel niet gevonden." });
        
                if (await _unitOfWork.Tafels.TafelnummerExistsAsync(viewModel.TafelNummer, viewModel.Id))
                {
                    return BadRequest(new { message = $"Tafelnummer {viewModel.TafelNummer} bestaat al." });
                }
        
                _mapper.Map(viewModel, tafel);
                _unitOfWork.Tafels.Update(tafel);
                await _unitOfWork.SaveChangesAsync();
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        
        [Authorize(Roles = "Eigenaar")]
        [HttpGet]
        public async Task<IActionResult> GetByIdV2(int id)
        {
            var tafel = await _unitOfWork.Tafels.GetByIdAsync(id);
            if (tafel == null)
                return NotFound();
        
            var viewModel = _mapper.Map<TafelBeheerViewModelV2>(tafel);
            return Ok(viewModel);
        }
        
    }
}

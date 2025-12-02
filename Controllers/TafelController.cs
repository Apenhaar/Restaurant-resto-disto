using Microsoft.AspNetCore.Mvc;

namespace Restaurant.Controllers
{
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

                // Eager load navigatie properties
                foreach (var reservatie in reservaties)
                {
                    var res = await _unitOfWork.Reservaties.GetReservatieMetDetailsAsync(reservatie.Id);
                    if (res != null)
                    {
                        reservatie.CustomUser = res.CustomUser;
                        reservatie.Tijdslot = res.Tijdslot;
                    }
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

    }
}

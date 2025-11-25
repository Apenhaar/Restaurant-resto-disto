using Microsoft.AspNetCore.Mvc;

namespace Restaurant.Controllers
{
    public class TafelController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IEmailService _mailService;
        UserManager<CustomUser> _userManager;
        public List<TijdslotViewModel>? Test_Tijdsloten { get; set; }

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

        public async Task<IActionResult> Index()
        {
            var tijdsloten = await _unitOfWork.Tijdsloten.GetAllAsync();

            var vm = new TafelViewModel
            {
                Datum = DateTime.Today,
                Tijdsloten = _mapper.Map<List<TijdslotViewModel>>(tijdsloten)
            };
            return View(vm);
        }
    }
}

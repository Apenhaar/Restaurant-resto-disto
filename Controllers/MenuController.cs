using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    public class MenuController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public MenuController(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            var eten = await _unitOfWork.Producten.GetProductenPerTypeAsync(2);
            var drinken = await _unitOfWork.Producten.GetProductenPerTypeAsync(1);

            var viewModel = new MenuViewModel
            {
                EtenProducten = MapProductenNaarViewModel(eten),
                DrinkenProducten = MapProductenNaarViewModel(drinken)
            };

            return View(viewModel);
        }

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

        private decimal BerekenHuidigePrijs(Product product)
        {
            return product.PrijsProducten
                .Where(pp => pp.DatumVanaf <= DateTime.Now)
                .OrderByDescending(pp => pp.DatumVanaf)
                .Select(pp => pp.Prijs)
                .FirstOrDefault();
        }
    }
}
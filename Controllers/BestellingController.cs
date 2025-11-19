using Microsoft.AspNetCore.Mvc;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    public class BestellingController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        // Hardcoded voor MVP (later vervangen met echte login)
        private const int HARDCODED_RESERVATIE_ID = 4;

        public BestellingController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // GET: Bestellen pagina (toont menu met bestelknoppen)
        public async Task<IActionResult> Bestellen()
        {
            var eten = await _unitOfWork.Producten.GetProductenPerTypeAsync(2);
            var drinken = await _unitOfWork.Producten.GetProductenPerTypeAsync(1);

            var viewModel = new MenuViewModel
            {
                EtenProducten = MapProductenNaarViewModel(eten),
                DrinkenProducten = MapProductenNaarViewModel(drinken)
            };

            return View("~/Views/Bestelling/Bestellen.cshtml", viewModel);
        }

        // POST: Voeg toe aan bestelling (AJAX)
        [HttpPost]
        public async Task<IActionResult> VoegToe(int productId, int aantal = 1)
        {
            try
            {
                var product = await _unitOfWork.Producten.GetProductMetDetailsAsync(productId);
                if (product == null)
                {
                    return Json(new { success = false, message = "Product niet gevonden" });
                }

                // Check of product al besteld is
                var bestaandeBestelling = await _unitOfWork.Bestellingen
                    .GetBestellingVoorProductAsync(HARDCODED_RESERVATIE_ID, productId);

                if (bestaandeBestelling != null)
                {
                    // Update aantal
                    bestaandeBestelling.Aantal += aantal;
                    _unitOfWork.Bestellingen.Update(bestaandeBestelling);
                }
                else
                {
                    // Nieuwe bestelling
                    var bestelling = new Bestelling
                    {
                        ReservatieId = HARDCODED_RESERVATIE_ID,
                        ProductId = productId,
                        Aantal = aantal,
                        StatusId = 1, // "In Behandeling"
                        TijdstipBestelling = DateTime.Now
                    };
                    await _unitOfWork.Bestellingen.AddAsync(bestelling);
                }

                await _unitOfWork.SaveChangesAsync();
                return Json(new { success = true, message = $"{product.Naam} toegevoegd!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Er ging iets mis: " + ex.Message });
            }
        }

        // GET: Haal huidige bestellingen op (AJAX - voor onderaan overzicht op Bestellen pagina)
        [HttpGet]
        public async Task<IActionResult> GetHuidigeBestellingen()
        {
            try
            {
                var bestellingen = await _unitOfWork.Bestellingen
                    .GetBestellingenVoorReservatieAsync(HARDCODED_RESERVATIE_ID);

                // Filter alleen "In Behandeling" bestellingen
                var viewModel = bestellingen
                    .Where(b => b.Status.Naam == "In Behandeling")
                    .Select(b => new
                    {
                        id = b.Id,
                        productId = b.ProductId,
                        productNaam = b.Product.Naam,
                        aantal = b.Aantal,
                        prijs = BerekenHuidigePrijs(b.Product),
                        totaal = b.Aantal * BerekenHuidigePrijs(b.Product)
                    }).ToList();

                return Json(new { success = true, bestellingen = viewModel });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Volledig bestellingsoverzicht (MijnBestellingen pagina)
        public async Task<IActionResult> MijnBestellingen()
        {
            var bestellingen = await _unitOfWork.Bestellingen
                .GetBestellingenVoorReservatieAsync(HARDCODED_RESERVATIE_ID);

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

        // POST: Verwijder bestelling
        [HttpPost]
        public async Task<IActionResult> Verwijderen(int bestellingId)
        {
            var bestelling = await _unitOfWork.Bestellingen.GetByIdAsync(bestellingId);
            if (bestelling == null) return NotFound();

            _unitOfWork.Bestellingen.Delete(bestelling);
            await _unitOfWork.SaveChangesAsync();

            TempData["Success"] = "Bestelling verwijderd";
            return RedirectToAction(nameof(MijnBestellingen));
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
    }
}
using Microsoft.AspNetCore.Mvc.Rendering;
using Restaurant.Models;

namespace Restaurant.ViewModels
{
    public class CategorieHerplaatsViewModel
    {
        public int TeVerwijderenCategorieId { get; set; }
        public string TeVerwijderenNaam { get; set; } = string.Empty;

        public int NieuweCategorieId { get; set; }

        public List<Product> Producten { get; set; } = new();

        public IEnumerable<SelectListItem> Categorieen { get; set; }
            = Enumerable.Empty<SelectListItem>();
    }
}
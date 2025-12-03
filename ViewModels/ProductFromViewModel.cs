using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Restaurant.ViewModels
{
    public class ProductFormViewModel
    {
        public int? Id { get; set; }

        // Naam
        [Required(ErrorMessage = "Naam is verplicht.")]
        [MaxLength(100)]
        public string Naam { get; set; } = string.Empty;

        // Beschrijving
        [MaxLength(500)]
        public string? Beschrijving { get; set; }

        // Allergenen
        [MaxLength(250)]
        public string? AllergenenInfo { get; set; }

        // Prijs die wordt ingevoerd
        [Required(ErrorMessage = "Prijs is verplicht.")]
        [Display(Name = "Prijs (€)")]
        [Range(0.01, 9999.99, ErrorMessage = "Prijs moet tussen 0.01 en 9999.99 liggen.")]
        public decimal? HuidigePrijs { get; set; }

        // Wordt niet gebruikt voor de prijsberekening (die gebeurt via DateTime.Now),
        // maar mag in het formulier blijven voor later uitbreiding
        public DateTime DatumVanaf { get; set; } = DateTime.Today;

        // Categorie
        [Required(ErrorMessage = "Categorie is verplicht.")]
        public int CategorieId { get; set; }

        // View dropdown lijst
        public IEnumerable<SelectListItem> Categorieen { get; set; } = Enumerable.Empty<SelectListItem>();

        // Suggestie van de dag?
        public bool IsSuggestie { get; set; }
    }
}
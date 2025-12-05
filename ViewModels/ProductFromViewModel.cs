using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace Restaurant.ViewModels
{
    public class ProductFormViewModel
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Naam is verplicht.")]
        [MaxLength(100)]
        public string Naam { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Beschrijving { get; set; }

        [MaxLength(250)]
        public string? AllergenenInfo { get; set; }

        [Required(ErrorMessage = "Prijs is verplicht.")]
        [Display(Name = "Prijs (€)")]
        [Range(0.01, 9999.99, ErrorMessage = "Prijs moet tussen 0.01 en 9999.99 liggen.")]
        public decimal? HuidigePrijs { get; set; }

        public DateTime DatumVanaf { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Categorie is verplicht.")]
        public int CategorieId { get; set; }

        public IEnumerable<SelectListItem> Categorieen { get; set; } = Enumerable.Empty<SelectListItem>();

        // Suggestie van de dag
        public bool IsSuggestie { get; set; }

        // ⬇️ NIEUW: Actief product toggle
        [Display(Name = "Actief product")]
        public bool Actief { get; set; } = true;
    }
}
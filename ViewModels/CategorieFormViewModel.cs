using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Restaurant.ViewModels
{
    public class CategorieFormViewModel
    {
        public int? Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Display(Name = "Categorienaam")]
        public string Naam { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Type")]
        public int TypeId { get; set; }

        public IEnumerable<SelectListItem> Types { get; set; } = Enumerable.Empty<SelectListItem>();
    }
}
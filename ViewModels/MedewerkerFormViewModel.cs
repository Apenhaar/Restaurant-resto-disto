using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Restaurant.ViewModels
{
    public class MedewerkerFormViewModel
    {
        public string? Id { get; set; }

        [Required]
        public string Voornaam { get; set; }

        [Required]
        public string Achternaam { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        // Alleen verplicht bij toevoegen
        [DataType(DataType.Password)]
        public string? TijdelijkWachtwoord { get; set; }

        [Required]
        public string GeselecteerdeRol { get; set; }

        public IEnumerable<SelectListItem>? Rollen { get; set; }

        public bool Actief { get; set; } = true;

        public bool IsNieuw => string.IsNullOrEmpty(Id);

        [Required]
        public int LandId { get; set; }

        public IEnumerable<SelectListItem>? Landen { get; set; }
    }
}
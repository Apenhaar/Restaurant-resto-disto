using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Restaurant.ViewModels
{
    public class RegisterViewModel
    {
        [Required, EmailAddress]
        public string Email { get; set; }

        [Required, DataType(DataType.Password)]
        public string Password { get; set; }

        [Required, DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Wachtwoorden komen niet overeen")]
        public string ConfirmPassword { get; set; }

        [Required]
        public string Voornaam { get; set; }

        [Required]
        public string Achternaam { get; set; }

        [Required]
        public string Adres { get; set; }

        [Required]
        public string Huisnummer { get; set; }

        [Required]
        public string Postcode { get; set; }

        [Required]
        public string Gemeente { get; set; }

        [Required]
        public int LandId { get; set; }

        // Voor de dropdown
        public IEnumerable<SelectListItem>? Landen { get; set; }

        public bool Actief { get; set; } = true;
    }
}
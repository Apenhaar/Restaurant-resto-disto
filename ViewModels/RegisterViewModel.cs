using System.ComponentModel.DataAnnotations;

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
        public int LandId { get; set; }

        public IEnumerable<SelectListItem>? Landen { get; set; }

        public bool Actief { get; set; } = true;
    }
}
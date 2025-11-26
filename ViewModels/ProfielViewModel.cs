namespace Restaurant.ViewModels
{
    public class ProfielViewModel
    {
        public string? Id { get; set; }

        [Required]
        public string Voornaam { get; set; }

        [Required]
        public string Achternaam { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        public string? Adres { get; set; }
        public string? Huisnummer { get; set; }
        public string? Postcode { get; set; }
        public string? Gemeente { get; set; }

        [Required]
        public int LandId { get; set; }

        public IEnumerable<SelectListItem>? Landen { get; set; }
    }
}
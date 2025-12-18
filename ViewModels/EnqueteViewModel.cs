using System.ComponentModel.DataAnnotations;

namespace Restaurant.ViewModels
{
    public class EnqueteViewModel
    {
        public int ReservatieId { get; set; }

        [Required(ErrorMessage = "Geef een score tussen 1 en 5 sterren")]
        [Range(1, 5, ErrorMessage = "Score moet tussen 1 en 5 liggen")]
        public int AantalSterren { get; set; }

        [MaxLength(500, ErrorMessage = "Opmerkingen mogen maximaal 500 karakters bevatten")]
        public string? Opmerkingen { get; set; }

        // Voor display in de view
        public string KlantNaam { get; set; } = string.Empty;

        public DateTime ReservatieDatum { get; set; }
        public string TijdslotNaam { get; set; } = string.Empty;
    }
}
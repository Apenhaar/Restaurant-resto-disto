using System.ComponentModel.DataAnnotations;

namespace Restaurant.ViewModels
{
    public class ReservatieViewModel
    {
        public int Id { get; set; }

        [Required]
        public DateTime Datum { get; set; }

        [Required]
        [Display(Name = "Tijdslot")]
        public int TijdslotId { get; set; }

        public List<TijdslotViewModel>? Tijdsloten { get; set; }
        public List<TijdslotViewModel>? AlternatieveTijdsloten { get; set; }

        [Required]
        [Range(1, 20)]
        [Display(Name = "Aantal personen")]
        public int AantalPersonen { get; set; }

        public string? Opmerking { get; set; }

        public TafelViewModel? GekozenTafel { get; set; }
    }
}

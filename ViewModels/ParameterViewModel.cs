using System.ComponentModel.DataAnnotations;

namespace Restaurant.ViewModels
{
    public class ParameterViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Naam is verplicht.")]
        [MaxLength(200)]
        public string Naam { get; set; }

        [Required(ErrorMessage = "Waarde is verplicht.")]
        [MaxLength(1000)]
        public string Waarde { get; set; }
    }
}
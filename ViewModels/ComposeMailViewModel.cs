using System.ComponentModel.DataAnnotations;

namespace Restaurant.ViewModels
{
    public class ComposeMailViewModel
    {
        public int Id { get; set; }

        public string? Naam { get; set; }

        [Required]
        [Display(Name = "Onderwerp")]
        public string Onderwerp { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Body")]
        public string Body { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Ontvanger")]
        public string? Ontvanger { get; set; }
    }
}
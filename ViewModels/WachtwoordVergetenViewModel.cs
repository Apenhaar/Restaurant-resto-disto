namespace Restaurant.ViewModels
{
    public class WachtwoordVergetenViewModel
    {
        [Required(ErrorMessage = "Email is verplicht")]
        [EmailAddress(ErrorMessage = "Geen geldig emailadres")]
        public string Email { get; set; }
    }
}
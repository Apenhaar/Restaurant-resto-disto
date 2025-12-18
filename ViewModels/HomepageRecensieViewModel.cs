namespace Restaurant.ViewModels
{
    public class HomepageRecensieViewModel
    {
        public string KlantNaam { get; set; } = string.Empty;
        public int AantalSterren { get; set; }
        public string? Opmerkingen { get; set; }
        public DateTime Datum { get; set; }
    }
}
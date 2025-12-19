namespace Restaurant.ViewModels
{
    public class TafelAfrekenViewModel
    {
        public int ReservatieId { get; set; }
        public string TafelNummers { get; set; } = string.Empty;
        public string KlantNaam { get; set; } = string.Empty;
        public int AantalPersonen { get; set; }
        public decimal TotaalBedrag { get; set; }
        public int AantalBestellingen { get; set; }
    }
}
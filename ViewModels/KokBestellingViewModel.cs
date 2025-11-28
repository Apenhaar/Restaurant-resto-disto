namespace Restaurant.ViewModels
{
    public class KokBestellingViewModel
    {
        public int Id { get; set; }
        public string ProductNaam { get; set; } = string.Empty;
        public int Aantal { get; set; }
        public string? Opmerking { get; set; }
        public DateTime TijdstipBestelling { get; set; }
        public int ReservatieId { get; set; }
        public string TafelNummer { get; set; } = "TBD";
        public int StatusId { get; set; }
        public string StatusNaam { get; set; } = string.Empty;
    }
}
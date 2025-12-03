namespace Restaurant.ViewModels
{
    public class OberBestellingViewModel
    {
        public int Id { get; set; }
        public string ProductNaam { get; set; } = string.Empty;
        public int Aantal { get; set; }
        public string? Opmerking { get; set; }
        public int StatusId { get; set; }
        public string StatusNaam { get; set; } = string.Empty;
        public int TypeId { get; set; }
        public string TypeNaam { get; set; } = string.Empty;
        public DateTime TijdstipBestelling { get; set; }
        public int ReservatieId { get; set; }
    }
}
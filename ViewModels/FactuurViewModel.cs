namespace Restaurant.ViewModels
{
    public class FactuurViewModel
    {
        public int ReservatieId { get; set; }
        public string KlantNaam { get; set; } = string.Empty;
        public string TafelNummers { get; set; } = string.Empty;
        public DateTime Datum { get; set; }
        public string TijdslotNaam { get; set; } = string.Empty;
        public List<FactuurItemViewModel> Items { get; set; } = new();
        public decimal TotaalBedrag { get; set; }
    }

    public class FactuurItemViewModel
    {
        public int BestellingId { get; set; }
        public string ProductNaam { get; set; } = string.Empty;
        public int Aantal { get; set; }
        public decimal PrijsPerStuk { get; set; }
        public decimal Subtotaal { get; set; }
        public string? Opmerking { get; set; }
    }
}
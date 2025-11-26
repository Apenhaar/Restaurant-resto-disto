namespace Restaurant.ViewModels
{
    public class WinkelmandjeItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductNaam { get; set; }
        public int Aantal { get; set; }
        public decimal Prijs { get; set; }
        public decimal Totaal { get; set; }
        public string? Opmerking { get; set; }
    }
}
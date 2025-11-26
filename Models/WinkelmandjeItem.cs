namespace Restaurant.Models
{
    public class WinkelmandjeItem
    {
        public int ProductId { get; set; }
        public string ProductNaam { get; set; }
        public int Aantal { get; set; }
        public decimal Prijs { get; set; }
        public string? Opmerking { get; set; }
    }
}
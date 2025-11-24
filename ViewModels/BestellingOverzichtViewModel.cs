namespace Restaurant.ViewModels
{
    // Deze class wordt gebruikt in BestellingOverzicht.cshtml
    public class BestellingOverzichtViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductNaam { get; set; }
        public string CategorieNaam { get; set; }
        public string TypeNaam { get; set; }
        public int Aantal { get; set; }
        public decimal Prijs { get; set; }
        public string? Opmerking { get; set; }
        public DateTime TijdstipBestelling { get; set; }
        public string StatusNaam { get; set; }

        // Berekende property
        public decimal Totaal => Prijs * Aantal;
    }
}
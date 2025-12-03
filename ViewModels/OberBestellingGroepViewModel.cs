namespace Restaurant.ViewModels
{
    public class OberBestellingGroepViewModel
    {
        public DateTime TijdstipBestelling { get; set; }
        public int ReservatieId { get; set; }
        public string TafelNummer { get; set; } = "TBD";

        public List<OberBestellingViewModel> EtenItems { get; set; } = new();
        public List<OberBestellingViewModel> DrinkenItems { get; set; } = new();

        // ✅ ETEN - Uitgebreide status properties (negeer geannuleerde items)
        public bool EtenAlleBesteld => 
            EtenItems.Any() && 
            EtenItems.All(i => i.StatusId == 5 || i.StatusId == 4); // Besteld of Geannuleerd
        
        public bool EtenAlleInBehandeling => 
            EtenItems.Any() && 
            EtenItems.All(i => i.StatusId == 1 || i.StatusId == 4); // In Behandeling of Geannuleerd
        
        public bool EtenAlleKlaar => 
            EtenItems.Any() && 
            EtenItems.All(i => i.StatusId == 2 || i.StatusId == 4); // Klaar of Geannuleerd
        
        public bool EtenAlleGeleverd => 
            EtenItems.Any() && 
            EtenItems.All(i => i.StatusId == 3 || i.StatusId == 4); // Geleverd of Geannuleerd

        // ✅ DRINKEN - Status properties (negeer geannuleerde items)
        public bool DrinkenAlleBesteld => 
            DrinkenItems.Any() && 
            DrinkenItems.All(i => i.StatusId == 5 || i.StatusId == 4); // Besteld of Geannuleerd
        
        public bool DrinkenAlleInBehandeling => 
            DrinkenItems.Any() && 
            DrinkenItems.All(i => i.StatusId == 1 || i.StatusId == 4); // In Behandeling of Geannuleerd
        
        public bool DrinkenAlleKlaar => 
            DrinkenItems.Any() && 
            DrinkenItems.All(i => i.StatusId == 2 || i.StatusId == 4); // Klaar of Geannuleerd
        
        public bool DrinkenAlleGeleverd => 
            DrinkenItems.Any() && 
            DrinkenItems.All(i => i.StatusId == 3 || i.StatusId == 4); // Geleverd of Geannuleerd

        // ✅ TOTAAL - Alles geleverd (negeer geannuleerde items)
        public bool AllesGeleverd =>
            (EtenItems.Any() ? EtenAlleGeleverd : true) &&
            (DrinkenItems.Any() ? DrinkenAlleGeleverd : true);
    }
}
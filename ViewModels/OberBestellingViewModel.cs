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
        public int TypeId { get; set; } // 1 = Drinken, 2 = Eten
        public string TypeNaam { get; set; } = string.Empty;
        public DateTime TijdstipBestelling { get; set; }
        public int ReservatieId { get; set; }
    }

    public class OberBestellingGroepViewModel
    {
        public DateTime TijdstipBestelling { get; set; }
        public int ReservatieId { get; set; }
        public string TafelNummer { get; set; } = "TBD";

        // Gesplitste lijsten
        public List<OberBestellingViewModel> EtenItems { get; set; } = new();
        public List<OberBestellingViewModel> DrinkenItems { get; set; } = new();

        // Computed properties voor eten
        public bool EtenAlleKlaar => EtenItems.Any() && EtenItems.All(i => i.StatusId == 2);
        public bool EtenAlleGeleverd => EtenItems.Any() && EtenItems.All(i => i.StatusId == 3);

        // Computed properties voor drinken
        public bool DrinkenAlleBesteld => DrinkenItems.Any() && DrinkenItems.All(i => i.StatusId == 5);
        public bool DrinkenAlleInBehandeling => DrinkenItems.Any() && DrinkenItems.All(i => i.StatusId == 1);
        public bool DrinkenAlleKlaar => DrinkenItems.Any() && DrinkenItems.All(i => i.StatusId == 2);
        public bool DrinkenAlleGeleverd => DrinkenItems.Any() && DrinkenItems.All(i => i.StatusId == 3);

        // ✅ TOEGEVOEGD: Check of alles geleverd is
        public bool AllesGeleverd =>
            (EtenItems.Any() ? EtenAlleGeleverd : true) &&
            (DrinkenItems.Any() ? DrinkenAlleGeleverd : true);
    }

    /// <summary>
    /// Hoofd ViewModel voor ober bestellingen overzicht
    /// </summary>
    public class OberBestellingenOverzichtViewModel
    {
        public List<OberBestellingGroepViewModel> ActieveGroepen { get; set; } = new();
        public List<OberBestellingGroepViewModel> GeleverdeGroepen { get; set; } = new();
    }
}
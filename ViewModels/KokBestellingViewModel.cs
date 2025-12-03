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

    public class KokBestellingGroepViewModel
    {
        public DateTime TijdstipBestelling { get; set; }
        public int ReservatieId { get; set; }
        public string TafelNummer { get; set; } = "TBD";
        public List<KokBestellingViewModel> Items { get; set; } = new();

        public bool AlleKlaar => Items.Any() && Items.All(i => i.StatusId == 2 || i.StatusId == 4); // Klaar of Geannuleerd
        public bool AlleInBehandeling => Items.Any() && Items.All(i => i.StatusId == 1 || i.StatusId == 4);
        public bool AlleBesteld => Items.Any() && Items.All(i => i.StatusId == 5 || i.StatusId == 4);

        public string GroepStatusClass
        {
            get
            {
                if (AlleKlaar) return "border-success";
                if (AlleInBehandeling) return "border-info";
                if (AlleBesteld) return "border-warning";
                return "border-secondary";
            }
        }

        public string GroepStatusBadge
        {
            get
            {
                if (AlleKlaar) return "bg-success";
                if (AlleInBehandeling) return "bg-info";
                if (AlleBesteld) return "bg-warning text-dark";
                return "bg-secondary";
            }
        }

        public string GroepStatusTekst
        {
            get
            {
                if (AlleKlaar) return "KLAAR";
                if (AlleInBehandeling) return "IN BEHANDELING";
                if (AlleBesteld) return "BESTELD";
                return "GEMENGD";
            }
        }
    }

    public class KokBestellingenOverzichtViewModel
    {
        public List<KokBestellingGroepViewModel> Groepen { get; set; } = new();
    }
}
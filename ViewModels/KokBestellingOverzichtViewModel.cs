namespace Restaurant.ViewModels
{
    public class KokBestellingenOverzichtViewModel
    {
        public List<KokBestellingGroepViewModel> ActieveGroepen { get; set; } = new();
        public List<KokBestellingGroepViewModel> KlareGroepen { get; set; } = new();
    }

    public class KokBestellingGroepViewModel
    {
        public DateTime TijdstipBestelling { get; set; }
        public int ReservatieId { get; set; }
        public string TafelNummer { get; set; } = "TBD";
        public List<KokBestellingViewModel> Items { get; set; } = new();
        public bool AlleKlaar => Items.All(i => i.StatusId == 2);
        public bool AlleInBehandeling => Items.All(i => i.StatusId == 1);
        public bool AlleBesteld => Items.All(i => i.StatusId == 5);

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
}
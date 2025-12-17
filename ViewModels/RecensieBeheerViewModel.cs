namespace Restaurant.ViewModels
{
    public class RecensieBeheerViewModel
    {
        public int ReservatieId { get; set; }
        public string KlantNaam { get; set; } = string.Empty;
        public DateTime Datum { get; set; }
        public int AantalSterren { get; set; }
        public string? Opmerkingen { get; set; }
        public bool ToonOpHomepage { get; set; }
    }

    public class RecensieBeheerOverzichtViewModel
    {
        public List<RecensieBeheerViewModel> GeselecteerdeRecensies { get; set; } = new();
        public List<RecensieBeheerViewModel> AndereRecensies { get; set; } = new();
    }
}
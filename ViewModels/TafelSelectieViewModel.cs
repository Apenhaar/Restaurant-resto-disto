namespace Restaurant.ViewModels
{
    public class TafelSelectieViewModel
    {
        public int ReservatieId { get; set; }
        public string KlantNaam { get; set; }
        public int AantalPersonen { get; set; }
        public List<TafelItemViewModel> Tafels { get; set; } = new();
    }

    public class TafelItemViewModel
    {
        public int Id { get; set; }
        public string TafelNummer { get; set; }
        public int AantalPersonen { get; set; }
        public int MinAantalPersonen { get; set; }
        public bool IsGeselecteerd { get; set; }
        public bool IsBeschikbaar { get; set; }
    }
}
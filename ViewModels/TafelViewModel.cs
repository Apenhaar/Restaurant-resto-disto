namespace Restaurant.ViewModels
{
    public class TafelViewModel
    {
        public List<ReservatieCardViewModel> Reservaties { get; set; } = new();
        public List<TijdslotViewModel> Tijdsloten { get; set; } = new();
        public DateTime Datum { get; set; }
        public int? TijdslotId { get; set; }
    }
    
    public class ReservatieCardViewModel
    {
        public int Id { get; set; }
        public string KlantNaam { get; set; }
        public DateTime Datum { get; set; }
        public string TijdslotNaam { get; set; }
        public int AantalPersonen { get; set; }
        public string? Opmerking { get; set; }
        public List<int> ToegewezenTafelIds { get; set; } = new();
        public bool IsAanwezig { get; set; }
    }
}
namespace Restaurant.ViewModels
{
    public class TafelViewModel
    {
        public List<Reservatie> Reservaties { get; set; } = new();
        public List<TijdslotViewModel> Tijdsloten { get; set; } = new();
        public DateTime Datum { get; set; }
        public int TijdslotId { get; set; }
    }
}

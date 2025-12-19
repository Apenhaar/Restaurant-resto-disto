namespace Restaurant.ViewModels;

public class ReservatieBeheerViewModel
{
    public int Id { get; set; }
    public string KlantNaam { get; set; }
    public DateTime Datum { get; set; }
    public int TijdslotId { get; set; }
    public int AantalPersonen { get; set; }
    public string? Opmerking { get; set; }
    public List<TijdslotViewModel> Tijdsloten { get; set; } = new();
}

public class ReservatieBeheerFilterViewModel
{
    public DateTime? Datum { get; set; }
    public int? TijdslotId { get; set; }
    public List<TijdslotViewModel> Tijdsloten { get; set; } = new();
    public List<ReservatieBeheerViewModel> Reservaties { get; set; } = new();
}

namespace Restaurant.Data.Repository;

using Restaurant.Models;

public interface IReservatieRepository : IGenericRepository<Reservatie>
{
    Task<List<Tijdslot>> GetAlternatieveTijdslotenAsync(DateTime datum, int aantalPersonen);

    Task<List<Reservatie>> GetReservatieByTimeslotAndDate(int tijdslotId, DateTime datum);

    Task<List<Reservatie>> GetReservatiesVoorKlantAsync(string klantId);

    Task<Reservatie?> GetReservatieMetDetailsAsync(int reservatieId);

    Task<bool> ZetReservatieAanwezigAsync(int reservatieId);

    // ✅ NIEUW: Voor recensie beheer
    Task<List<Reservatie>> GetRecensiesMetEvaluatieAsync();

    Task<List<Reservatie>> GetGeselecteerdeRecensiesAsync();
}
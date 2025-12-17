namespace Restaurant.Data.Repository;
using Restaurant.Models;

public interface ITafelRepository : IGenericRepository<Tafel>
{
    Task<List<Tafel>> GetAvailableTablesAsync(DateTime datum, int tijdslotId, int aantalPersonen);
    Task<List<Tafel>> GetActiveTafels();
    Task<bool> WijsTafelsAanReservatieToeAsync(int reservatieId, List<int> tafelIds);
    Task<List<int>> GetToegewezenTafelIdsAsync(int reservatieId);
    Task<List<Tafel>> GetByIdsAsync(List<int> tafelIds);
    Task<bool> TafelnummerExistsAsync(string tafelnummer, int? excludeId = null);
    
    
    
}




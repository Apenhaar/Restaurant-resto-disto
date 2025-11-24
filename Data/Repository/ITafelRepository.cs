namespace Restaurant.Data.Repository;
using Restaurant.Models;

public interface ITafelRepository : IGenericRepository<Tafel>
{
    Task<List<Tafel>> GetAvailableTablesAsync(DateTime datum, int tijdslotId, int aantalPersonen);
    Task<List<Tafel>> GetActiveTafels();
}



using Restaurant.Models;

namespace Restaurant.Data.Repository
{
    public interface IBestellingRepository : IGenericRepository<Bestelling>
    {
        Task<List<Bestelling>> GetBestellingenVoorReservatieAsync(int reservatieId);

        Task<Bestelling?> GetBestellingVoorProductAsync(int reservatieId, int productId);

        Task<List<Bestelling>> GetAlleBestellingenMetDetailsAsync(); // ✅ NIEUW
    }
}
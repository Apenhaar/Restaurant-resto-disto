using Microsoft.EntityFrameworkCore;
using Restaurant.Models;

namespace Restaurant.Data.Repository
{
    public class BestellingRepository : GenericRepository<Bestelling>, IBestellingRepository
    {
        public BestellingRepository(RestaurantContext context) : base(context)
        {
        }

        public async Task<List<Bestelling>> GetBestellingenVoorReservatieAsync(int reservatieId)
        {
            return await _context.Bestellingen
                .Include(b => b.Product)
                    .ThenInclude(p => p.Categorie)
                        .ThenInclude(c => c.Type)
                .Include(b => b.Product.PrijsProducten)
                .Include(b => b.Status)
                .Include(b => b.Reservatie)
                .Where(b => b.ReservatieId == reservatieId)
                .OrderByDescending(b => b.TijdstipBestelling)
                .ToListAsync();
        }

        public async Task<Bestelling?> GetBestellingVoorProductAsync(int reservatieId, int productId)
        {
            return await _context.Bestellingen
                .FirstOrDefaultAsync(b =>
                    b.ReservatieId == reservatieId &&
                    b.ProductId == productId);
        }

        public async Task<List<Bestelling>> GetAlleBestellingenMetDetailsAsync()
        {
            return await _context.Bestellingen
                .Include(b => b.Product)
                    .ThenInclude(p => p.Categorie)
                        .ThenInclude(c => c.Type)
                .Include(b => b.Status)
                .Include(b => b.Reservatie)
                    .ThenInclude(r => r.Tafellijsten) // ✅ NIEUW
                        .ThenInclude(tl => tl.Tafel)  // ✅ NIEUW
                .ToListAsync();
        }
    }
}
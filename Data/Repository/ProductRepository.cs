using Microsoft.EntityFrameworkCore;
using Restaurant.Models;

namespace Restaurant.Data.Repository
{
    public class ProductRepository : GenericRepository<Product>, IProductRepository
    {
        public ProductRepository(RestaurantContext context) : base(context)
        {
        }

        public async Task<List<Product>> GetProductenPerTypeAsync(int typeId)
        {
            return await _context.Producten
                .Include(p => p.Categorie)
                .ThenInclude(c => c.Type)
                .Include(p => p.PrijsProducten)
                .Where(p => p.Actief && p.Categorie.TypeId == typeId)
                .OrderBy(p => p.Categorie.Naam)
                .ThenBy(p => p.Naam)
                .ToListAsync();
        }

        // ✅ NIEUWE METHODE: Haal producten op voor meerdere TypeIds
        public async Task<List<Product>> GetProductenPerTypeIdsAsync(List<int> typeIds)
        {
            return await _context.Producten
                .Include(p => p.Categorie)
                .ThenInclude(c => c.Type)
                .Include(p => p.PrijsProducten)
                .Where(p => p.Actief && typeIds.Contains(p.Categorie.TypeId))
                .OrderBy(p => p.Categorie.TypeId) // Sorteer eerst op Type
                .ThenBy(p => p.Categorie.Naam)    // Daarna op Categorie
                .ThenBy(p => p.Naam)              // En dan op productnaam
                .ToListAsync();
        }

        public async Task<List<Product>> GetActieveProductenMetPrijsAsync()
        {
            return await _context.Producten
                .Include(p => p.Categorie)
                .Include(p => p.PrijsProducten)
                .Where(p => p.Actief)
                .ToListAsync();
        }

        public async Task<Product?> GetProductMetDetailsAsync(int id)
        {
            return await _context.Producten
                .Include(p => p.Categorie)
                .ThenInclude(c => c.Type)
                .Include(p => p.PrijsProducten)
                .FirstOrDefaultAsync(p => p.Id == id);
        }
    }
}
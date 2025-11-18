using Microsoft.EntityFrameworkCore;
using Restaurant.Models;

namespace Restaurant.Data.Repository
{
    public class StatusRepository : GenericRepository<Status>, IStatusRepository
    {
        public StatusRepository(RestaurantContext context) : base(context)
        {
        }

        public async Task<Status?> GetByNaamAsync(string naam)
        {
            return await _context.Statussen
                .FirstOrDefaultAsync(s => s.Naam == naam);
        }
    }
}
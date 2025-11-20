namespace Restaurant.Data.Repository
{
    public class TafelRepository : GenericRepository<Tafel>, ITafelRepository
    {
        public TafelRepository(RestaurantContext context) : base(context)
        {
        }


        public async Task<List<Tafel>> GetActiveTafels() { 
            List<Tafel> tafels = await _context.Tafels
                .Where(t => t.Actief)
                .ToListAsync();
            return tafels;
        }

        public async Task<List<Tafel>> GetAvailableTablesAsync(
            DateTime datum,
            int tijdslotId,
            int aantalPersonen)
        {
            return await _context.Tafels
                .Include(t => t.TafelLijsten)
                    .ThenInclude(tl => tl.Reservatie)
                .Where(t =>
                    t.Actief &&
                    t.AantalPersonen >= aantalPersonen &&
                    !t.TafelLijsten.Any(tl =>
                        tl.Reservatie.Datum == datum.Date &&
                        tl.Reservatie.TijdSlotId == tijdslotId))
                .OrderBy(t => t.AantalPersonen)
                .ToListAsync();
        }
    }
}
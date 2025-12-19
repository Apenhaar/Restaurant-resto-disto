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
                    t.MinAantalPersonen <= aantalPersonen &&
                    !t.TafelLijsten.Any(tl =>
                        tl.Reservatie.Datum == datum.Date &&
                        tl.Reservatie.TijdSlotId == tijdslotId))
                .OrderBy(t => t.AantalPersonen)
                .ToListAsync();
        }
        public async Task<bool> WijsTafelsAanReservatieToeAsync(int reservatieId, List<int> tafelIds)
        {
            try
            {
                // Verwijder bestaande toewijzingen
                var bestaandeToewijzingen = await _context.TafelLijsten
                    .Where(tl => tl.ReservatieId == reservatieId)
                    .ToListAsync();
        
                _context.TafelLijsten.RemoveRange(bestaandeToewijzingen);
        
                // Voeg nieuwe toewijzingen toe
                if (tafelIds.Any())
                {
                    foreach (var tafelId in tafelIds)
                    {
                        var tafelLijst = new TafelLijst
                        {
                            ReservatieId = reservatieId,
                            TafelId = tafelId
                        };
                        await _context.TafelLijsten.AddAsync(tafelLijst);
                    }
                }
        
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }
        public async Task<List<int>> GetToegewezenTafelIdsAsync(int reservatieId)
        {
            return await _context.TafelLijsten
                .Where(tl => tl.ReservatieId == reservatieId)
                .Select(tl => tl.TafelId)
                .ToListAsync();
        }
        
        public async Task<List<Tafel>> GetByIdsAsync(List<int> tafelIds)
        {
            return await _context.Tafels
                .Where(t => tafelIds.Contains(t.Id))
                .ToListAsync();
        }
        public async Task<bool> TafelnummerExistsAsync(string tafelnummer, int? excludeId = null)
        {
            return await _context.Tafels
                .AnyAsync(t => t.TafelNummer == tafelnummer && (!excludeId.HasValue || t.Id != excludeId.Value));
        }
        
        
        
    }
    
}
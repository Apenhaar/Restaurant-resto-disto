namespace Restaurant.Data.Repository
{
    public class ReservatieRepository : GenericRepository<Reservatie>, IReservatieRepository
    {
        public ReservatieRepository(RestaurantContext context) : base(context)
        {
        }

        public async Task<List<Reservatie>> GetReservatieByTimeslotAndDate(
            int tijdslotId,
            DateTime datum)
        {
            return await _context.Reservaties
                .Where(r =>
                    r.TijdSlotId == tijdslotId &&
                    r.Datum == datum.Date)
                .ToListAsync();
        }

        public async Task<List<Tijdslot>> GetAlternatieveTijdslotenAsync(
            DateTime datum,
            int aantalPersonen)
        {
            // alle tijdsloten ophalen
            var tijdsloten = await _context.Tijdslots
                .Where(t => t.Actief)
                .OrderBy(t => t.Naam)
                .ToListAsync();

            List<Tijdslot> alternatieven = new();

            foreach (var ts in tijdsloten)
            {
                bool heeftVrijeTafel = await _context.Tafels
                    .Include(t => t.TafelLijsten)
                        .ThenInclude(tl => tl.Reservatie)
                    .AnyAsync(t =>
                        t.Actief &&
                        t.AantalPersonen >= aantalPersonen &&
                        !t.TafelLijsten.Any(tl =>
                            tl.Reservatie.Datum == datum.Date &&
                            tl.Reservatie.TijdSlotId == ts.Id));

                if (heeftVrijeTafel)
                    alternatieven.Add(ts);
            }

            return alternatieven;
        }

        public async Task<List<Reservatie>> GetReservatiesVoorKlantAsync(string klantId)
        {
            return await _context.Reservaties
                .Include(r => r.Tijdslot)
                .Where(r => r.KlantId == klantId)
                .ToListAsync();
        }

        public async Task<Reservatie?> GetReservatieMetDetailsAsync(int reservatieId)
        {
            return await _context.Reservaties
                .Include(r => r.CustomUser)
                .Include(r => r.Tijdslot)
                .FirstOrDefaultAsync(r => r.Id == reservatieId);
        }

        public async Task<bool> ZetReservatieAanwezigAsync(int reservatieId)
        {
            try
            {
                var reservatie = await _context.Reservaties.FindAsync(reservatieId);
                if (reservatie == null) return false;

                reservatie.IsAanwezig = true;
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        // ✅ NIEUW: Haal alle recensies op met evaluatie
        public async Task<List<Reservatie>> GetRecensiesMetEvaluatieAsync()
        {
            return await _context.Reservaties
                .Include(r => r.CustomUser)
                .Where(r => r.EvaluatieAantalSterren.HasValue && r.EvaluatieAantalSterren > 0)
                .OrderByDescending(r => r.ToonOpHomepage)
                .ThenByDescending(r => r.Datum)
                .ToListAsync();
        }

        // ✅ NIEUW: Haal geselecteerde recensies voor homepage op
        public async Task<List<Reservatie>> GetGeselecteerdeRecensiesAsync()
        {
            return await _context.Reservaties
                .Include(r => r.CustomUser)
                .Where(r => r.ToonOpHomepage && r.EvaluatieAantalSterren.HasValue)
                .OrderByDescending(r => r.Datum)
                .Take(5) // Max 5 recensies op homepage
                .ToListAsync();
        }
    }
}
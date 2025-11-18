namespace Restaurant.Data.Repository
{
    public class ParameterRepository : GenericRepository<Parameter>, IParameterRepository
    {
        public ParameterRepository(RestaurantContext context) : base(context)
        {
        }
        public async Task<Parameter> GetMaxPersonenPerReservatie()
        {
            return await _context.Parameters.FirstAsync(p => p.Naam == "MaxPersonenPerReservatie");
        }
        public async Task<Parameter> GetMaxReservaties()
        {
            return await _context.Parameters.FirstAsync(p => p.Naam == "MaxReservaties");
        }
        public async Task<Parameter> GetMinPersonenPerReservatie()
        {
            return await _context.Parameters.FirstAsync(p => p.Naam == "MinPersonenPerReservatie");
        } public async Task<Parameter> GetMaxDagenVooruitReserveren()
        {
            return await _context.Parameters.FirstAsync(p => p.Naam == "MaxDagenVooruitReserveren");
        }   
    }
}

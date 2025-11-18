namespace Restaurant.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly RestaurantContext _context;

        public IProductRepository Producten { get; }
        public IBestellingRepository Bestellingen { get; }
        public IStatusRepository Statussen { get; }

        public UnitOfWork(RestaurantContext context,
            IProductRepository producten,
            IBestellingRepository bestellingen,
            IStatusRepository statussen)
        {
            _context = context;
            Producten = producten;
            Bestellingen = bestellingen;
            Statussen = statussen;
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
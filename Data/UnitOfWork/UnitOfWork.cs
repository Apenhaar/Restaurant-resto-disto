namespace Restaurant.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly RestaurantContext _context;

        public IProductRepository Producten { get; }
        public IBestellingRepository Bestellingen { get; }
        public IStatusRepository Statussen { get; }
        public ITafelRepository Tafels { get; }
        public IReservatieRepository Reservaties { get; }
        public IParameterRepository Parameters { get; }

        public UnitOfWork(RestaurantContext context,
            IProductRepository producten,
            IBestellingRepository bestellingen,
            IStatusRepository statussen)
        public IGenericRepository<Tijdslot> Tijdsloten { get; }
        public IGenericRepository<TafelLijst> TafelLijsten { get; }

        public UnitOfWork(
            RestaurantContext context, 
            IProductRepository producten, 
            ITafelRepository tafels,
            IReservatieRepository reservaties,
            IParameterRepository parameters,
            IGenericRepository<Tijdslot> tijdsloten,
            IGenericRepository<TafelLijst> tafellijsten)
        {
            _context = context;

            Producten = producten;
            Bestellingen = bestellingen;
            Statussen = statussen;

            Tafels = tafels;
            Reservaties = reservaties;
            Parameters = parameters;
            Tijdsloten = tijdsloten;
            TafelLijsten = tafellijsten;
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
namespace Restaurant.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly RestaurantContext _context;

        public IProductRepository Producten { get; }
        public IMailRepository Mails { get; }

        public UnitOfWork(RestaurantContext context, IProductRepository producten, IMailRepository mails)
        {
            _context = context;
            Producten = producten;
            Mails = mails;
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
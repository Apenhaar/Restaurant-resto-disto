
namespace Restaurant.Data.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly RestaurantContext _context;

        public IProductRepository Producten { get; }

        public UnitOfWork(RestaurantContext context, IProductRepository producten)
        {
            _context = context;
            Producten = producten;
        }

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}

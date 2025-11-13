

namespace Restaurant.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        IProductRepository Producten { get; }

        Task<int> SaveChangesAsync();
    }
}

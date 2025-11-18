namespace Restaurant.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        IProductRepository Producten { get; }
        IBestellingRepository Bestellingen { get; }
        IStatusRepository Statussen { get; }

        Task<int> SaveChangesAsync();
    }
}
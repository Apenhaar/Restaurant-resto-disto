namespace Restaurant.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        IMailRepository Mails { get; }
        IProductRepository Producten { get; }

        Task<int> SaveChangesAsync();
    }
}


using Restaurant.Models;

namespace Restaurant.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        IProductRepository Producten { get; }


        ITafelRepository Tafels { get; }
        IReservatieRepository Reservaties { get; }
        IParameterRepository Parameters { get; }

        IGenericRepository<Tijdslot> Tijdsloten { get; }
        IGenericRepository<TafelLijst> TafelLijsten { get; }

        Task<int> SaveChangesAsync();
    }
}

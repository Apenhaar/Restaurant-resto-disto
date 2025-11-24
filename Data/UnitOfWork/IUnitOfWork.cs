namespace Restaurant.Data.UnitOfWork
{
    public interface IUnitOfWork
    {
        IMailRepository Mails { get; }
        IProductRepository Producten { get; }
        IBestellingRepository Bestellingen { get; }
        IStatusRepository Statussen { get; }


        ITafelRepository Tafels { get; }
        IReservatieRepository Reservaties { get; }
        IParameterRepository Parameters { get; }

        IGenericRepository<Tijdslot> Tijdsloten { get; }
        IGenericRepository<TafelLijst> TafelLijsten { get; }

        Task<int> SaveChangesAsync();
    }
}
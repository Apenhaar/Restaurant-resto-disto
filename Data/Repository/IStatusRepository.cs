namespace Restaurant.Data.Repository
{
    public interface IStatusRepository : IGenericRepository<Status>
    {
        Task<Status?> GetByNaamAsync(string naam);
    }
}
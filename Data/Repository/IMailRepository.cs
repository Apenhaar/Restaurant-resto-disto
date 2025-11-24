namespace Restaurant.Data.Repository
{
    public interface IMailRepository : IGenericRepository<Mail>
    {
        Task<List<Mail>> GetAllEmails();

        Task<Mail> GetByIdAsync(int id);

        Task Delete(Mail email);
    }
}
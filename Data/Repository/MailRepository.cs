namespace Restaurant.Data.Repository
{
    public class MailRepository : GenericRepository<Mail>, IMailRepository
    {
        private readonly RestaurantContext _context;

        public MailRepository(RestaurantContext context) : base(context)
        {
            _context = context;
        }

        public async Task<List<Mail>> GetAllEmails()
        {
            return await _context.Mails.ToListAsync();
        }

        public async Task<Mail> GetByIdAsync(int id)
        {
            return await _context.Mails.FindAsync(id);
        }

        public async Task Delete(Mail email)
        {
            _context.Mails.Remove(email);
            await _context.SaveChangesAsync();
        }
    }
}
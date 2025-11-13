public interface IProductRepository : IGenericRepository<Product>
{
    Task<List<Product>> GetProductenPerTypeAsync(int typeId); // 1=Dranken, 2=Eten
    Task<List<Product>> GetActieveProductenMetPrijsAsync();
    Task<Product?> GetProductMetDetailsAsync(int id);
}
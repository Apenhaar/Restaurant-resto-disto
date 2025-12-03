namespace Restaurant.Data.Repository;

using Restaurant.Models;

public interface IProductRepository : IGenericRepository<Product>
{
    Task<List<Product>> GetProductenPerTypeAsync(int typeId);

    Task<List<Product>> GetProductenPerTypeIdsAsync(List<int> typeIds); // ✅ NIEUW

    Task<List<Product>> GetActieveProductenMetPrijsAsync();

    Task<Product?> GetProductMetDetailsAsync(int id);
}
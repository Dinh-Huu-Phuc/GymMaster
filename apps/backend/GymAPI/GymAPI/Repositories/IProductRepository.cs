using GymAPI.Models;
using GymAPI.DTOs;

namespace GymAPI.Repositories
{
    public interface IProductRepository
    {
        Task<PagedResult<Product>> GetProductsAsync(ProductQueryParameters parameters);
        Task<Product?> GetProductByIdAsync(int id);
        Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId);
        Task<Product> CreateProductAsync(Product product);
        Task<Product> UpdateProductAsync(Product product);
        Task DeleteProductAsync(int id);
    }
}
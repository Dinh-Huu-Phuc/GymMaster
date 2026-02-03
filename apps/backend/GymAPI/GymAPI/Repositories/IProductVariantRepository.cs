using GymAPI.Models;

namespace GymAPI.Repositories
{
    public interface IProductVariantRepository
    {
        Task<IEnumerable<ProductVariant>> GetAllVariantsAsync();
        Task<ProductVariant?> GetVariantByIdAsync(int id);
        Task<IEnumerable<ProductVariant>> GetVariantsByProductIdAsync(int productId);
        Task<IEnumerable<ProductVariant>> GetVariantsBySizeAsync(string size);
        Task<IEnumerable<ProductVariant>> GetVariantsByColorAsync(string color);
        Task<IEnumerable<ProductVariant>> GetInStockVariantsAsync();
        Task<ProductVariant> CreateVariantAsync(ProductVariant variant);
        Task<ProductVariant?> UpdateVariantAsync(int id, ProductVariant variant);
        Task<bool> DeleteVariantAsync(int id);
        Task<bool> VariantExistsAsync(int id);
        Task<bool> UpdateStockQuantityAsync(int id, int quantity);
    }
}
using GymAPI.Models;

namespace GymAPI.Repositories
{
    public interface IDiscountRepository
    {
        Task<IEnumerable<Discount>> GetAllDiscountsAsync();
        Task<Discount?> GetDiscountByIdAsync(int id);
        Task<IEnumerable<Discount>> GetActiveDiscountsAsync();
        Task<IEnumerable<Discount>> GetDiscountsByProductIdAsync(int productId);
        Task<Discount> CreateDiscountAsync(Discount discount);
        Task<Discount?> UpdateDiscountAsync(int id, Discount discount);
        Task<bool> DeleteDiscountAsync(int id);
        Task<bool> DiscountExistsAsync(int id);
        Task<bool> AddProductToDiscountAsync(int discountId, int productId);
        Task<bool> RemoveProductFromDiscountAsync(int discountId, int productId);
    }
}
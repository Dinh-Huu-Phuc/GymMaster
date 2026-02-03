using GymAPI.Models;

namespace GymAPI.Services
{
    public interface IPricingService
    {
        decimal CalculateFinalPrice(Product product, DateTime currentDate);
        bool IsOnSale(Product product, DateTime currentDate);
        Discount? GetActiveDiscount(Product product, DateTime currentDate);
    }
}
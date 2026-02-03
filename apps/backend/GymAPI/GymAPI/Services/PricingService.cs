using GymAPI.Models;

namespace GymAPI.Services
{
    public class PricingService : IPricingService
    {
        public decimal CalculateFinalPrice(Product product, DateTime currentDate)
        {
            // Handle edge cases and validation
            if (product == null)
                throw new ArgumentNullException(nameof(product));
            
            if (product.BasePrice < 0)
                throw new ArgumentException("Base price cannot be negative", nameof(product));

            var activeDiscount = GetActiveDiscount(product, currentDate);
            if (activeDiscount != null)
            {
                // Ensure discount percentage is valid (0-1 range)
                var discountPercent = Math.Max(0, Math.Min(1, activeDiscount.DiscountPercent));
                var finalPrice = product.BasePrice * (1 - (decimal)discountPercent);
                
                // Ensure final price is never negative
                return Math.Max(0, finalPrice);
            }
            return product.BasePrice;
        }

        public bool IsOnSale(Product product, DateTime currentDate)
        {
            if (product == null)
                return false;
                
            return GetActiveDiscount(product, currentDate) != null;
        }

        public Discount? GetActiveDiscount(Product product, DateTime currentDate)
        {
            if (product?.Discounts == null)
                return null;

            return product.Discounts.FirstOrDefault(d => 
                d != null && 
                currentDate >= d.StartDate && 
                currentDate <= d.EndDate &&
                d.DiscountPercent > 0); // Only consider valid discounts
        }
    }
}
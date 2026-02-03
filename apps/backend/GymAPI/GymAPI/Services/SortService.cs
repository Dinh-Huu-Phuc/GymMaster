using GymAPI.Models;

namespace GymAPI.Services
{
    public class SortService : ISortService
    {
        public IQueryable<Product> ApplySorting(IQueryable<Product> query, string? sortBy)
        {
            if (query == null)
                throw new ArgumentNullException(nameof(query));

            return sortBy?.ToLower().Trim() switch
            {
                "price_asc" => ApplyPriceSorting(query, ascending: true),
                "price_desc" => ApplyPriceSorting(query, ascending: false),
                "rating" => query.OrderByDescending(p => p.AverageRating).ThenBy(p => p.Name),
                _ => query.OrderBy(p => p.Name) // Default sorting
            };
        }

        private IQueryable<Product> ApplyPriceSorting(IQueryable<Product> query, bool ascending)
        {
            var currentDate = DateTime.UtcNow;
            
            // Calculate final price in the query for sorting
            // This uses a complex expression that calculates the final price considering active discounts
            if (ascending)
            {
                return query.OrderBy(p => 
                    p.Discounts.Any(d => currentDate >= d.StartDate && currentDate <= d.EndDate && d.DiscountPercent > 0)
                        ? p.BasePrice * (1 - (decimal)p.Discounts
                            .Where(d => currentDate >= d.StartDate && currentDate <= d.EndDate && d.DiscountPercent > 0)
                            .Select(d => d.DiscountPercent)
                            .FirstOrDefault())
                        : p.BasePrice
                ).ThenBy(p => p.Name);
            }
            else
            {
                return query.OrderByDescending(p => 
                    p.Discounts.Any(d => currentDate >= d.StartDate && currentDate <= d.EndDate && d.DiscountPercent > 0)
                        ? p.BasePrice * (1 - (decimal)p.Discounts
                            .Where(d => currentDate >= d.StartDate && currentDate <= d.EndDate && d.DiscountPercent > 0)
                            .Select(d => d.DiscountPercent)
                            .FirstOrDefault())
                        : p.BasePrice
                ).ThenBy(p => p.Name);
            }
        }
    }
}
using GymAPI.Models;
using GymAPI.DTOs;

namespace GymAPI.Services
{
    public class FilterService : IFilterService
    {
        public IQueryable<Product> ApplyFilters(IQueryable<Product> query, ProductQueryParameters parameters)
        {
            if (query == null)
                throw new ArgumentNullException(nameof(query));
            
            if (parameters == null)
                return query;

            // Apply category filter
            if (parameters.CategoryId.HasValue && parameters.CategoryId.Value > 0)
            {
                query = query.Where(p => p.CategoryId == parameters.CategoryId.Value);
            }
            
            // Apply discount filter
            if (parameters.HasDiscount.HasValue)
            {
                var currentDate = DateTime.UtcNow;
                if (parameters.HasDiscount.Value)
                {
                    // Filter products WITH active discounts
                    query = query.Where(p => p.Discounts.Any(d => 
                        d != null &&
                        currentDate >= d.StartDate && 
                        currentDate <= d.EndDate &&
                        d.DiscountPercent > 0));
                }
                else
                {
                    // Filter products WITHOUT active discounts
                    query = query.Where(p => !p.Discounts.Any(d => 
                        d != null &&
                        currentDate >= d.StartDate && 
                        currentDate <= d.EndDate &&
                        d.DiscountPercent > 0));
                }
            }
            
            return query;
        }
    }
}
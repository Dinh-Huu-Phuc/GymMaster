using GymAPI.Models;

namespace GymAPI.Services
{
    public interface ISortService
    {
        IQueryable<Product> ApplySorting(IQueryable<Product> query, string? sortBy);
    }
}
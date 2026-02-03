using GymAPI.Models;
using GymAPI.DTOs;

namespace GymAPI.Services
{
    public interface IFilterService
    {
        IQueryable<Product> ApplyFilters(IQueryable<Product> query, ProductQueryParameters parameters);
    }
}
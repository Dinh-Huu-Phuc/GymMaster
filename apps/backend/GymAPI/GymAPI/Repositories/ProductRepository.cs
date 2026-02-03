using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;
using GymAPI.DTOs;
using GymAPI.Services;

namespace GymAPI.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly GymDbContext _context;
        private readonly IFilterService _filterService;
        private readonly ISortService _sortService;

        public ProductRepository(GymDbContext context, IFilterService filterService, ISortService sortService)
        {
            _context = context;
            _filterService = filterService;
            _sortService = sortService;
        }

        public async Task<PagedResult<Product>> GetProductsAsync(ProductQueryParameters parameters)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Discounts)
                .Include(p => p.Variants)
                .AsQueryable();

            // Apply filters
            query = _filterService.ApplyFilters(query, parameters);

            // Apply sorting
            query = _sortService.ApplySorting(query, parameters.SortBy);

            // Get total count before pagination
            var totalCount = await query.CountAsync();

            // Apply pagination
            var items = await query
                .Skip((parameters.PageIndex - 1) * parameters.PageSize)
                .Take(parameters.PageSize)
                .ToListAsync();

            var totalPages = (int)Math.Ceiling((double)totalCount / parameters.PageSize);

            return new PagedResult<Product>
            {
                Items = items,
                TotalCount = totalCount,
                PageIndex = parameters.PageIndex,
                PageSize = parameters.PageSize,
                TotalPages = totalPages,
                HasPreviousPage = parameters.PageIndex > 1,
                HasNextPage = parameters.PageIndex < totalPages
            };
        }

        public async Task<Product?> GetProductByIdAsync(int id)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Discounts)
                .Include(p => p.Variants)
                .Include(p => p.Reviews)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId)
        {
            return await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Discounts)
                .Where(p => p.CategoryId == categoryId)
                .ToListAsync();
        }

        public async Task<Product> CreateProductAsync(Product product)
        {
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            
            // Return the product with includes
            return await GetProductByIdAsync(product.Id) ?? product;
        }

        public async Task<Product> UpdateProductAsync(Product product)
        {
            _context.Products.Update(product);
            await _context.SaveChangesAsync();
            
            // Return the updated product with includes
            return await GetProductByIdAsync(product.Id) ?? product;
        }

        public async Task DeleteProductAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
        }
    }
}
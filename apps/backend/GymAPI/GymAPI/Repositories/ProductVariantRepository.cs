using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;

namespace GymAPI.Repositories
{
    public class ProductVariantRepository : IProductVariantRepository
    {
        private readonly GymDbContext _context;

        public ProductVariantRepository(GymDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ProductVariant>> GetAllVariantsAsync()
        {
            return await _context.ProductVariants
                .Include(v => v.Product)
                .OrderBy(v => v.Product.Name)
                .ThenBy(v => v.Size)
                .ThenBy(v => v.Color)
                .ToListAsync();
        }

        public async Task<ProductVariant?> GetVariantByIdAsync(int id)
        {
            return await _context.ProductVariants
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<IEnumerable<ProductVariant>> GetVariantsByProductIdAsync(int productId)
        {
            return await _context.ProductVariants
                .Include(v => v.Product)
                .Where(v => v.ProductId == productId)
                .OrderBy(v => v.Size)
                .ThenBy(v => v.Color)
                .ToListAsync();
        }

        public async Task<IEnumerable<ProductVariant>> GetVariantsBySizeAsync(string size)
        {
            return await _context.ProductVariants
                .Include(v => v.Product)
                .Where(v => v.Size == size)
                .OrderBy(v => v.Product.Name)
                .ThenBy(v => v.Color)
                .ToListAsync();
        }

        public async Task<IEnumerable<ProductVariant>> GetVariantsByColorAsync(string color)
        {
            return await _context.ProductVariants
                .Include(v => v.Product)
                .Where(v => v.Color == color)
                .OrderBy(v => v.Product.Name)
                .ThenBy(v => v.Size)
                .ToListAsync();
        }

        public async Task<IEnumerable<ProductVariant>> GetInStockVariantsAsync()
        {
            return await _context.ProductVariants
                .Include(v => v.Product)
                .Where(v => v.StockQuantity > 0)
                .OrderBy(v => v.Product.Name)
                .ThenBy(v => v.Size)
                .ThenBy(v => v.Color)
                .ToListAsync();
        }

        public async Task<ProductVariant> CreateVariantAsync(ProductVariant variant)
        {
            _context.ProductVariants.Add(variant);
            await _context.SaveChangesAsync();
            return variant;
        }

        public async Task<ProductVariant?> UpdateVariantAsync(int id, ProductVariant variant)
        {
            var existingVariant = await _context.ProductVariants.FindAsync(id);
            if (existingVariant == null)
            {
                return null;
            }

            existingVariant.Size = variant.Size;
            existingVariant.Color = variant.Color;
            existingVariant.PriceModifier = variant.PriceModifier;
            existingVariant.StockQuantity = variant.StockQuantity;

            await _context.SaveChangesAsync();
            return existingVariant;
        }

        public async Task<bool> DeleteVariantAsync(int id)
        {
            var variant = await _context.ProductVariants.FindAsync(id);
            if (variant == null)
            {
                return false;
            }

            _context.ProductVariants.Remove(variant);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> VariantExistsAsync(int id)
        {
            return await _context.ProductVariants.AnyAsync(v => v.Id == id);
        }

        public async Task<bool> UpdateStockQuantityAsync(int id, int quantity)
        {
            var variant = await _context.ProductVariants.FindAsync(id);
            if (variant == null)
            {
                return false;
            }

            variant.StockQuantity = quantity;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
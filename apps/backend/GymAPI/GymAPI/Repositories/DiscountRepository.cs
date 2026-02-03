using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;

namespace GymAPI.Repositories
{
    public class DiscountRepository : IDiscountRepository
    {
        private readonly GymDbContext _context;

        public DiscountRepository(GymDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Discount>> GetAllDiscountsAsync()
        {
            return await _context.Discounts
                .Include(d => d.Products)
                .OrderByDescending(d => d.StartDate)
                .ToListAsync();
        }

        public async Task<Discount?> GetDiscountByIdAsync(int id)
        {
            return await _context.Discounts
                .Include(d => d.Products)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<IEnumerable<Discount>> GetActiveDiscountsAsync()
        {
            var currentDate = DateTime.UtcNow;
            return await _context.Discounts
                .Include(d => d.Products)
                .Where(d => currentDate >= d.StartDate && currentDate <= d.EndDate)
                .OrderByDescending(d => d.DiscountPercent)
                .ToListAsync();
        }

        public async Task<IEnumerable<Discount>> GetDiscountsByProductIdAsync(int productId)
        {
            return await _context.Discounts
                .Include(d => d.Products)
                .Where(d => d.Products.Any(p => p.Id == productId))
                .OrderByDescending(d => d.StartDate)
                .ToListAsync();
        }

        public async Task<Discount> CreateDiscountAsync(Discount discount)
        {
            _context.Discounts.Add(discount);
            await _context.SaveChangesAsync();
            return discount;
        }

        public async Task<Discount?> UpdateDiscountAsync(int id, Discount discount)
        {
            var existingDiscount = await _context.Discounts.FindAsync(id);
            if (existingDiscount == null)
            {
                return null;
            }

            existingDiscount.DiscountPercent = discount.DiscountPercent;
            existingDiscount.StartDate = discount.StartDate;
            existingDiscount.EndDate = discount.EndDate;

            await _context.SaveChangesAsync();
            return existingDiscount;
        }

        public async Task<bool> DeleteDiscountAsync(int id)
        {
            var discount = await _context.Discounts.FindAsync(id);
            if (discount == null)
            {
                return false;
            }

            _context.Discounts.Remove(discount);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DiscountExistsAsync(int id)
        {
            return await _context.Discounts.AnyAsync(d => d.Id == id);
        }

        public async Task<bool> AddProductToDiscountAsync(int discountId, int productId)
        {
            var discount = await _context.Discounts
                .Include(d => d.Products)
                .FirstOrDefaultAsync(d => d.Id == discountId);
            
            var product = await _context.Products.FindAsync(productId);

            if (discount == null || product == null)
            {
                return false;
            }

            if (!discount.Products.Contains(product))
            {
                discount.Products.Add(product);
                await _context.SaveChangesAsync();
            }

            return true;
        }

        public async Task<bool> RemoveProductFromDiscountAsync(int discountId, int productId)
        {
            var discount = await _context.Discounts
                .Include(d => d.Products)
                .FirstOrDefaultAsync(d => d.Id == discountId);

            var product = discount?.Products.FirstOrDefault(p => p.Id == productId);

            if (discount == null || product == null)
            {
                return false;
            }

            discount.Products.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
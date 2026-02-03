using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;

namespace GymAPI.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly GymDbContext _context;

        public UserRepository(GymDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<User?> GetByMembershipIdAsync(string membershipId)
        {
            return await _context.Users.FirstOrDefaultAsync(u => u.MembershipId == membershipId);
        }

        public async Task<User?> GetByIdAsync(int userId)
        {
            return await _context.Users.FindAsync(userId);
        }

        public async Task<User> CreateAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task<User> UpdateAsync(User user)
        {
            user.UpdatedAt = DateTime.UtcNow;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _context.Users.AnyAsync(u => u.Email == email);
        }

        public async Task<bool> PhoneExistsAsync(string phone)
        {
            return await _context.Users.AnyAsync(u => u.Phone == phone);
        }

        public async Task<string> GenerateUniqueMembershipIdAsync()
        {
            string membershipId;
            bool exists;
            
            do
            {
                // Generate membership ID format: GYM + 6 digits
                var random = new Random();
                var number = random.Next(100000, 999999);
                membershipId = $"GYM{number}";
                
                exists = await _context.Users.AnyAsync(u => u.MembershipId == membershipId);
            } 
            while (exists);

            return membershipId;
        }
    }
}
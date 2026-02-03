using GymAPI.Models;

namespace GymAPI.Repositories
{
    public interface IAdminRepository
    {
        Task<Admin?> GetByEmailAsync(string email);
        Task<Admin?> GetByIdAsync(int adminId);
        Task<Admin> CreateAsync(Admin admin);
        Task<Admin> UpdateAsync(Admin admin);
        Task<bool> EmailExistsAsync(string email);
    }
}
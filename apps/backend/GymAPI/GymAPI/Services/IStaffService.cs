using GymAPI.DTOs;
using GymAPI.Models;

namespace GymAPI.Services
{
    public interface IStaffService
    {
        Task<StaffLoginResponseDto?> LoginAsync(StaffLoginDto loginDto);
        Task<StaffDto?> GetStaffByIdAsync(int staffId);
        Task<StaffDto?> GetStaffByUsernameAsync(string username);
        Task<List<StaffDto>> GetAllStaffAsync();
        Task<StaffDto> CreateStaffAsync(CreateStaffDto createDto);
        Task<StaffDto?> UpdateStaffAsync(int staffId, UpdateStaffDto updateDto);
        Task<bool> DeleteStaffAsync(int staffId);
        Task<bool> ChangePasswordAsync(int staffId, ChangePasswordDto changePasswordDto);
        Task<bool> UsernameExistsAsync(string username);
        Task<bool> EmailExistsAsync(string email);
        Task<LinkResult> LinkStaffToTrainerAsync(int staffId, int trainerId);
        Task<PTStatsDto?> GetPTStatsAsync(int staffId);
    }
}

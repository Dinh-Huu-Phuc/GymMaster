using GymAPI.Data;
using GymAPI.DTOs;
using GymAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace GymAPI.Services
{
    public class StaffService : IStaffService
    {
        private readonly GymDbContext _context;
        private readonly IConfiguration _configuration;

        public StaffService(GymDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<StaffLoginResponseDto?> LoginAsync(StaffLoginDto loginDto)
        {
            var staff = await _context.Staff
                .Include(s => s.Trainer)
                .FirstOrDefaultAsync(s => s.Username == loginDto.Username);

            if (staff == null || staff.Status != "ACTIVE")
            {
                return null;
            }

            // Verify password
            if (!BCrypt.Net.BCrypt.Verify(loginDto.Password, staff.PasswordHash))
            {
                return null;
            }

            // Generate JWT token
            var token = GenerateJwtToken(staff);

            var staffDto = MapToDto(staff);

            return new StaffLoginResponseDto
            {
                Token = token,
                Staff = staffDto
            };
        }

        public async Task<StaffDto?> GetStaffByIdAsync(int staffId)
        {
            var staff = await _context.Staff
                .Include(s => s.Trainer)
                .FirstOrDefaultAsync(s => s.StaffId == staffId);

            return staff == null ? null : MapToDto(staff);
        }

        public async Task<StaffDto?> GetStaffByUsernameAsync(string username)
        {
            var staff = await _context.Staff
                .Include(s => s.Trainer)
                .FirstOrDefaultAsync(s => s.Username == username);

            return staff == null ? null : MapToDto(staff);
        }

        public async Task<List<StaffDto>> GetAllStaffAsync()
        {
            var staffList = await _context.Staff
                .Include(s => s.Trainer)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return staffList.Select(MapToDto).ToList();
        }

        public async Task<StaffDto> CreateStaffAsync(CreateStaffDto createDto)
        {
            // Check if username already exists
            if (await UsernameExistsAsync(createDto.Username))
            {
                throw new InvalidOperationException("Username đã tồn tại");
            }

            // Check if email already exists
            if (await EmailExistsAsync(createDto.Email))
            {
                throw new InvalidOperationException("Email đã tồn tại");
            }

            // Hash password
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(createDto.Password);

            // Serialize permissions to JSON
            var permissionsJson = JsonSerializer.Serialize(createDto.Permissions);

            var staff = new Staff
            {
                FullName = createDto.FullName,
                Username = createDto.Username,
                Email = createDto.Email,
                PasswordHash = passwordHash,
                PhoneNumber = createDto.PhoneNumber,
                Role = createDto.Role,
                Permissions = permissionsJson,
                TrainerId = createDto.TrainerId,
                AvatarUrl = createDto.AvatarUrl,
                Notes = createDto.Notes,
                Status = "ACTIVE",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Staff.Add(staff);
            await _context.SaveChangesAsync();

            // Reload with trainer info
            await _context.Entry(staff).Reference(s => s.Trainer).LoadAsync();

            return MapToDto(staff);
        }

        public async Task<StaffDto?> UpdateStaffAsync(int staffId, UpdateStaffDto updateDto)
        {
            var staff = await _context.Staff
                .Include(s => s.Trainer)
                .FirstOrDefaultAsync(s => s.StaffId == staffId);

            if (staff == null)
            {
                return null;
            }

            // Update fields if provided
            if (!string.IsNullOrEmpty(updateDto.FullName))
                staff.FullName = updateDto.FullName;

            if (!string.IsNullOrEmpty(updateDto.Email))
            {
                // Check if new email already exists (excluding current staff)
                var emailExists = await _context.Staff
                    .AnyAsync(s => s.Email == updateDto.Email && s.StaffId != staffId);
                if (emailExists)
                {
                    throw new InvalidOperationException("Email đã tồn tại");
                }
                staff.Email = updateDto.Email;
            }

            if (updateDto.PhoneNumber != null)
                staff.PhoneNumber = updateDto.PhoneNumber;

            if (!string.IsNullOrEmpty(updateDto.Role))
                staff.Role = updateDto.Role;

            if (!string.IsNullOrEmpty(updateDto.Status))
                staff.Status = updateDto.Status;

            if (updateDto.Permissions != null)
                staff.Permissions = JsonSerializer.Serialize(updateDto.Permissions);

            if (updateDto.TrainerId.HasValue)
                staff.TrainerId = updateDto.TrainerId.Value;

            if (updateDto.AvatarUrl != null)
                staff.AvatarUrl = updateDto.AvatarUrl;

            if (updateDto.Notes != null)
                staff.Notes = updateDto.Notes;

            staff.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return MapToDto(staff);
        }

        public async Task<bool> DeleteStaffAsync(int staffId)
        {
            var staff = await _context.Staff.FindAsync(staffId);
            if (staff == null)
            {
                return false;
            }

            _context.Staff.Remove(staff);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> ChangePasswordAsync(int staffId, ChangePasswordDto changePasswordDto)
        {
            var staff = await _context.Staff.FindAsync(staffId);
            if (staff == null)
            {
                return false;
            }

            // Verify current password
            if (!BCrypt.Net.BCrypt.Verify(changePasswordDto.CurrentPassword, staff.PasswordHash))
            {
                throw new InvalidOperationException("Mật khẩu hiện tại không đúng");
            }

            // Hash new password
            staff.PasswordHash = BCrypt.Net.BCrypt.HashPassword(changePasswordDto.NewPassword);
            staff.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> UsernameExistsAsync(string username)
        {
            return await _context.Staff.AnyAsync(s => s.Username == username);
        }

        public async Task<bool> EmailExistsAsync(string email)
        {
            return await _context.Staff.AnyAsync(s => s.Email == email);
        }

        private StaffDto MapToDto(Staff staff)
        {
            // Deserialize permissions from JSON
            List<string> permissions = new List<string>();
            if (!string.IsNullOrEmpty(staff.Permissions))
            {
                try
                {
                    permissions = JsonSerializer.Deserialize<List<string>>(staff.Permissions) ?? new List<string>();
                }
                catch
                {
                    permissions = new List<string>();
                }
            }

            // ✅ Ưu tiên avatar của Trainer nếu Staff không có avatar
            string? avatarUrl = staff.AvatarUrl;
            if (string.IsNullOrEmpty(avatarUrl) && staff.Trainer != null)
            {
                avatarUrl = staff.Trainer.ImageUrl;
            }

            return new StaffDto
            {
                StaffId = staff.StaffId,
                FullName = staff.FullName,
                Username = staff.Username,
                Email = staff.Email,
                PhoneNumber = staff.PhoneNumber,
                Role = staff.Role,
                Status = staff.Status,
                Permissions = permissions,
                TrainerId = staff.TrainerId,
                TrainerName = staff.Trainer?.Name,
                HourlyRate = staff.Trainer?.HourlyRate, // ✅ Lấy hourlyRate từ Trainer
                AvatarUrl = avatarUrl, // ✅ Ưu tiên Trainer avatar nếu Staff không có
                Notes = staff.Notes,
                CreatedAt = staff.CreatedAt,
                UpdatedAt = staff.UpdatedAt
            };
        }

        private string GenerateJwtToken(Staff staff)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, staff.StaffId.ToString()),
                new Claim(ClaimTypes.Name, staff.Username),
                new Claim(ClaimTypes.Email, staff.Email),
                new Claim(ClaimTypes.Role, staff.Role),
                new Claim("UserType", "Staff") // Distinguish from regular users and admins
            };

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(Convert.ToDouble(jwtSettings["ExpiryInHours"])),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<LinkResult> LinkStaffToTrainerAsync(int staffId, int trainerId)
        {
            try
            {
                // 1. Kiểm tra Staff tồn tại
                var staff = await _context.Staff.FindAsync(staffId);
                if (staff == null)
                {
                    return new LinkResult
                    {
                        Success = false,
                        Message = $"Không tìm thấy Staff với ID {staffId}"
                    };
                }

                // 2. Kiểm tra Trainer tồn tại
                var trainer = await _context.Trainers.FindAsync(trainerId);
                if (trainer == null)
                {
                    return new LinkResult
                    {
                        Success = false,
                        Message = $"Không tìm thấy Trainer với ID {trainerId}"
                    };
                }

                // 3. Cập nhật liên kết 2 chiều
                staff.TrainerId = trainerId;
                trainer.StaffId = staffId;

                staff.UpdatedAt = DateTime.UtcNow;

                // 4. Lưu thay đổi
                await _context.SaveChangesAsync();

                return new LinkResult
                {
                    Success = true,
                    Message = $"Đã liên kết Staff '{staff.FullName}' (ID={staffId}) với Trainer '{trainer.Name}' (ID={trainerId}) thành công!"
                };
            }
            catch (Exception ex)
            {
                return new LinkResult
                {
                    Success = false,
                    Message = $"Lỗi khi liên kết: {ex.Message}"
                };
            }
        }

        public async Task<PTStatsDto?> GetPTStatsAsync(int staffId)
        {
            // Find staff
            var staff = await _context.Staff.FindAsync(staffId);
            if (staff == null)
            {
                return null;
            }

            // If staff doesn't have a trainer, return empty stats
            if (!staff.TrainerId.HasValue)
            {
                return new PTStatsDto
                {
                    TotalBookings = 0,
                    CompletedBookings = 0,
                    CancelledBookings = 0,
                    PendingBookings = 0,
                    TotalRevenue = 0,
                    TotalCommission = 0,
                    AverageRating = 0,
                    TotalRatings = 0
                };
            }

            var trainerId = staff.TrainerId.Value;

            // Get all bookings for this trainer
            var bookings = await _context.PTBookings
                .Where(b => b.TrainerId == trainerId)
                .ToListAsync();

            // Calculate statistics
            var totalBookings = bookings.Count;
            var completedBookings = bookings.Count(b => b.Status == "Completed");
            var cancelledBookings = bookings.Count(b => b.Status == "Cancelled");
            var pendingBookings = bookings.Count(b => b.Status == "Pending" || b.Status == "Confirmed");

            // Calculate revenue (only completed bookings)
            var completedBookingsList = bookings.Where(b => b.Status == "Completed").ToList();
            decimal totalRevenue = 0;
            foreach (var booking in completedBookingsList)
            {
                if (booking.HourlyRate.HasValue)
                {
                    var duration = (booking.EndTime - booking.StartTime).TotalHours;
                    totalRevenue += booking.HourlyRate.Value * (decimal)duration;
                }
            }

            // Get commission (30% of revenue)
            var totalCommission = totalRevenue * 0.3m;

            // Get ratings
            var ratings = await _context.PTRatings
                .Where(r => r.TrainerId == trainerId)
                .ToListAsync();

            var totalRatings = ratings.Count;
            var averageRating = totalRatings > 0 ? ratings.Average(r => r.Rating) : 0;

            return new PTStatsDto
            {
                TotalBookings = totalBookings,
                CompletedBookings = completedBookings,
                CancelledBookings = cancelledBookings,
                PendingBookings = pendingBookings,
                TotalRevenue = totalRevenue,
                TotalCommission = totalCommission,
                AverageRating = Math.Round(averageRating, 1),
                TotalRatings = totalRatings
            };
        }
    }
}

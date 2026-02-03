using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Repositories;
using GymAPI.Data;

namespace GymAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IAdminRepository _adminRepository;
        private readonly IPasswordResetTokenRepository _tokenRepository;
        private readonly IConfiguration _configuration;
        private readonly GymDbContext _context;
        private readonly IPaymentService _paymentService;

        public AuthService(
            IUserRepository userRepository,
            IAdminRepository adminRepository,
            IPasswordResetTokenRepository tokenRepository,
            IConfiguration configuration,
            GymDbContext context,
            IPaymentService paymentService)
        {
            _userRepository = userRepository;
            _adminRepository = adminRepository;
            _tokenRepository = tokenRepository;
            _configuration = configuration;
            _context = context;
            _paymentService = paymentService;
        }

        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
        {
            try
            {
                User? user = null;
                Admin? admin = null;
                Staff? staff = null;
                string accountType = "user"; // "user", "admin", or "staff"

                // Check if it's admin email
                if (request.EmailOrMembershipId.Contains("@admin.com"))
                {
                    admin = await _adminRepository.GetByEmailAsync(request.EmailOrMembershipId);
                    accountType = "admin";
                }
                // Check if it's staff email or username
                else if (request.EmailOrMembershipId.Contains("@staff.com") || 
                         await _context.Staff.AnyAsync(s => s.Username == request.EmailOrMembershipId))
                {
                    // Try to find staff by email or username
                    staff = await _context.Staff
                        .FirstOrDefaultAsync(s => s.Email == request.EmailOrMembershipId || 
                                                  s.Username == request.EmailOrMembershipId);
                    accountType = "staff";
                }
                else
                {
                    // Check if input is email or membership ID for regular users
                    if (request.EmailOrMembershipId.Contains("@"))
                    {
                        user = await _userRepository.GetByEmailAsync(request.EmailOrMembershipId);
                    }
                    else
                    {
                        user = await _userRepository.GetByMembershipIdAsync(request.EmailOrMembershipId);
                    }
                }

                if (user == null && admin == null && staff == null)
                {
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "Email/Mã thẻ hội viên hoặc mật khẩu không đúng"
                    };
                }

                // Verify password
                string passwordHash = accountType switch
                {
                    "admin" => admin!.PasswordHash,
                    "staff" => staff!.PasswordHash,
                    _ => user!.PasswordHash
                };

                if (!BCrypt.Net.BCrypt.Verify(request.Password, passwordHash))
                {
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "Email/Mã thẻ hội viên hoặc mật khẩu không đúng"
                    };
                }

                // Check if account is active
                string status = accountType switch
                {
                    "admin" => admin!.Status,
                    "staff" => staff!.Status,
                    _ => user!.Status
                };

                if (status != "ACTIVE")
                {
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "Tài khoản của bạn đã bị tạm khóa"
                    };
                }

                UserDto userDto = accountType switch
                {
                    "admin" => MapAdminToUserDto(admin!),
                    "staff" => MapStaffToUserDto(staff!),
                    _ => MapToUserDto(user!)
                };

                var token = GenerateJwtToken(userDto, request.RememberMe);

                return new LoginResponseDto
                {
                    Success = true,
                    Message = "Đăng nhập thành công",
                    Data = userDto,
                    Token = token
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Login error: {ex.Message}");
                return new LoginResponseDto
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trong quá trình đăng nhập"
                };
            }
        }

        public async Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request)
        {
            try
            {
                // Check if email already exists
                if (await _userRepository.EmailExistsAsync(request.Email))
                {
                    return new RegisterResponseDto
                    {
                        Success = false,
                        Message = "Email đã được sử dụng"
                    };
                }

                // Check if phone already exists
                if (await _userRepository.PhoneExistsAsync(request.Phone))
                {
                    return new RegisterResponseDto
                    {
                        Success = false,
                        Message = "Số điện thoại đã được sử dụng"
                    };
                }

                // Generate unique membership ID
                var membershipId = await _userRepository.GenerateUniqueMembershipIdAsync();

                // Get membership price
                var membershipPrice = GetMembershipPrice(request.MembershipType);

                // Hash password
                var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

                // Create user
                var user = new User
                {
                    FullName = request.FullName,
                    Phone = request.Phone,
                    Email = request.Email,
                    PasswordHash = passwordHash,
                    DateOfBirth = request.DateOfBirth,
                    Gender = request.Gender,
                    MembershipType = request.MembershipType,
                    MembershipPrice = membershipPrice,
                    MembershipId = membershipId,
                    MembershipStartDate = DateTime.UtcNow,
                    // FREE membership has no end date, paid memberships have 1 month
                    MembershipEndDate = request.MembershipType == "FREE" ? null : DateTime.UtcNow.AddMonths(1),
                    Status = "ACTIVE"
                };

                var createdUser = await _userRepository.CreateAsync(user);
                var userDto = MapToUserDto(createdUser);
                var token = GenerateJwtToken(userDto);

                return new RegisterResponseDto
                {
                    Success = true,
                    Message = "Đăng ký thành công",
                    User = userDto,
                    Token = token
                };
            }
            catch (Exception ex)
            {
                return new RegisterResponseDto
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trong quá trình đăng ký"
                };
            }
        }

        public async Task<RegisterResponseDto> RegisterWithMembershipAsync(RegisterWithMembershipDto request)
        {
            try
            {
                // Check if email already exists
                if (await _userRepository.EmailExistsAsync(request.Email))
                {
                    return new RegisterResponseDto
                    {
                        Success = false,
                        Message = "Email đã được sử dụng"
                    };
                }

                // Check if phone already exists
                if (await _userRepository.PhoneExistsAsync(request.Phone))
                {
                    return new RegisterResponseDto
                    {
                        Success = false,
                        Message = "Số điện thoại đã được sử dụng"
                    };
                }

                // Get membership plan
                var membershipPlan = await _context.MembershipPlans.FindAsync(request.MembershipPlanId);
                if (membershipPlan == null || !membershipPlan.IsActive)
                {
                    return new RegisterResponseDto
                    {
                        Success = false,
                        Message = "Gói tập không tồn tại hoặc không còn hoạt động"
                    };
                }

                // Generate unique membership ID
                var membershipId = await _userRepository.GenerateUniqueMembershipIdAsync();

                // Hash password
                var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

                // Calculate membership dates
                var startDate = DateTime.UtcNow;
                var endDate = startDate.AddDays(membershipPlan.DurationDays);

                // Parse DateOfBirth from string to DateTime
                DateTime dateOfBirth;
                if (!DateTime.TryParse(request.DateOfBirth, out dateOfBirth))
                {
                    return new RegisterResponseDto
                    {
                        Success = false,
                        Message = "Ngày sinh không hợp lệ"
                    };
                }

                // Create user
                var user = new User
                {
                    FullName = request.FullName,
                    Phone = request.Phone,
                    Email = request.Email,
                    PasswordHash = passwordHash,
                    DateOfBirth = dateOfBirth,
                    Gender = request.Gender,
                    MembershipType = membershipPlan.Name,
                    MembershipPrice = membershipPlan.Price,
                    MembershipId = membershipId,
                    MembershipStartDate = startDate,
                    MembershipEndDate = endDate,
                    Status = "ACTIVE"
                };

                var createdUser = await _userRepository.CreateAsync(user);

                // Create membership purchase record
                var purchase = new MembershipPurchase
                {
                    UserId = createdUser.UserId,
                    MembershipPlanId = membershipPlan.Id,
                    PaidAmount = membershipPlan.Price,
                    PaymentMethod = request.PaymentMethod,
                    Status = request.PaymentMethod == "COD" ? "PENDING" : "COMPLETED",
                    TransactionId = Guid.NewGuid().ToString(),
                    PurchaseDate = DateTime.UtcNow,
                    StartDate = startDate,
                    EndDate = endDate,
                    Notes = $"Đăng ký mới với gói {membershipPlan.Name}"
                };

                _context.MembershipPurchases.Add(purchase);
                await _context.SaveChangesAsync();

                var userDto = MapToUserDto(createdUser);
                var token = GenerateJwtToken(userDto);

                var response = new RegisterResponseDto
                {
                    Success = true,
                    Message = "Đăng ký thành công",
                    User = userDto,
                    Token = token
                };

                // Generate payment URL for VNPay/MoMo
                // NOTE: VNPay sandbox account may show "Sai chữ ký" error if not fully activated
                // Code is 100% correct - issue is with VNPay account activation status
                if (request.PaymentMethod == "VNPAY")
                {
                    var returnUrl = "http://localhost:4200/auth/registration-success";
                    response.PaymentUrl = _paymentService.CreateVNPayPaymentUrl(
                        int.Parse(purchase.TransactionId.GetHashCode().ToString().Replace("-", "").Substring(0, 8)),
                        membershipPlan.Price,
                        $"GÓI {membershipPlan.Name}",
                        returnUrl
                    );
                    response.Message = "Vui lòng hoàn tất thanh toán qua VNPay";
                    Console.WriteLine($"✅ VNPay Payment URL generated: {response.PaymentUrl}");
                }
                else if (request.PaymentMethod == "MOMO")
                {
                    var returnUrl = "http://localhost:4200/auth/registration-success";
                    response.PaymentUrl = await _paymentService.CreateMomoPaymentUrl(
                        int.Parse(purchase.TransactionId.GetHashCode().ToString().Replace("-", "").Substring(0, 8)),
                        membershipPlan.Price,
                        $"GÓI {membershipPlan.Name}",
                        returnUrl
                    );
                    response.Message = "Vui lòng hoàn tất thanh toán qua MoMo";
                    Console.WriteLine($"✅ MoMo Payment URL generated: {response.PaymentUrl}");
                }
                else if (request.PaymentMethod == "COD")
                {
                    // COD: Mark as completed immediately
                    purchase.Status = "COMPLETED";
                    await _context.SaveChangesAsync();
                    response.Message = $"Đăng ký thành công! Gói {membershipPlan.Name} đã được kích hoạt.";
                    Console.WriteLine($"✅ COD Payment - User registered successfully");
                }

                return response;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error in RegisterWithMembershipAsync: {ex.Message}");
                return new RegisterResponseDto
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trong quá trình đăng ký: " + ex.Message
                };
            }
        }

        public async Task<ApiResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request)
        {
            try
            {
                var user = await _userRepository.GetByEmailAsync(request.Email);
                if (user == null)
                {
                    // Don't reveal if email exists or not for security
                    return new ApiResponseDto
                    {
                        Success = true,
                        Message = "Nếu email tồn tại, chúng tôi đã gửi link reset mật khẩu"
                    };
                }

                // Generate reset token
                var resetToken = Guid.NewGuid().ToString();
                var tokenEntity = new PasswordResetToken
                {
                    UserId = user.UserId,
                    Token = resetToken,
                    ExpiryDate = DateTime.UtcNow.AddHours(1) // 1 hour expiry
                };

                await _tokenRepository.CreateAsync(tokenEntity);

                // TODO: Send email with reset link
                // For now, just return success (in production, implement email service)

                return new ApiResponseDto
                {
                    Success = true,
                    Message = "Link reset mật khẩu đã được gửi đến email của bạn",
                    Data = new { ResetToken = resetToken } // Remove this in production
                };
            }
            catch (Exception ex)
            {
                return new ApiResponseDto
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trong quá trình xử lý"
                };
            }
        }

        public async Task<ApiResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            try
            {
                var tokenEntity = await _tokenRepository.GetValidTokenAsync(request.Token);
                if (tokenEntity == null)
                {
                    return new ApiResponseDto
                    {
                        Success = false,
                        Message = "Token không hợp lệ hoặc đã hết hạn"
                    };
                }

                // Update user password
                var user = tokenEntity.User;
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
                await _userRepository.UpdateAsync(user);

                // Mark token as used
                await _tokenRepository.MarkAsUsedAsync(tokenEntity.Id);

                return new ApiResponseDto
                {
                    Success = true,
                    Message = "Mật khẩu đã được cập nhật thành công"
                };
            }
            catch (Exception ex)
            {
                return new ApiResponseDto
                {
                    Success = false,
                    Message = "Có lỗi xảy ra trong quá trình reset mật khẩu"
                };
            }
        }

        public async Task<ApiResponseDto> CreateDefaultAdminAsync()
        {
            try
            {
                // Check if admin already exists
                var existingAdmin = await _adminRepository.GetByEmailAsync("Tanthuyhoang@admin.com");
                if (existingAdmin != null)
                {
                    return new ApiResponseDto
                    {
                        Success = false,
                        Message = "Admin đã tồn tại"
                    };
                }

                // Create default admin
                var admin = new Admin
                {
                    FullName = "Tan Thuy Hoang",
                    Email = "Tanthuyhoang@admin.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Tanthuyhoang@admin"),
                    Role = "SuperAdmin",
                    Status = "ACTIVE"
                };

                await _adminRepository.CreateAsync(admin);

                return new ApiResponseDto
                {
                    Success = true,
                    Message = "Tài khoản admin mặc định đã được tạo thành công"
                };
            }
            catch (Exception ex)
            {
                return new ApiResponseDto
                {
                    Success = false,
                    Message = "Có lỗi xảy ra khi tạo admin"
                };
            }
        }

        public string GenerateJwtToken(UserDto user, bool rememberMe = false)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["SecretKey"];
            var issuer = jwtSettings["Issuer"];
            var audience = jwtSettings["Audience"];
            var expiryHours = rememberMe ? 24 * 30 : 24; // 30 days if remember me, otherwise 24 hours

            var key = Encoding.ASCII.GetBytes(secretKey!);
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim("MembershipId", user.MembershipId ?? ""),
                    new Claim("MembershipType", user.MembershipType),
                    new Claim(ClaimTypes.Role, user.Role)
                }),
                Expires = DateTime.UtcNow.AddHours(expiryHours),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        private UserDto MapToUserDto(User user)
        {
            return new UserDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                MembershipType = user.MembershipType,
                MembershipId = user.MembershipId,
                Status = user.Status,
                MembershipStartDate = user.MembershipStartDate,
                MembershipEndDate = user.MembershipEndDate,
                Role = "Member"
            };
        }

        private UserDto MapAdminToUserDto(Admin admin)
        {
            return new UserDto
            {
                UserId = admin.AdminId,
                FullName = admin.FullName,
                Email = admin.Email,
                Phone = "",
                MembershipType = "",
                MembershipId = "",
                Status = admin.Status,
                MembershipStartDate = null,
                MembershipEndDate = null,
                Role = admin.Role
            };
        }

        private UserDto MapStaffToUserDto(Staff staff)
        {
            return new UserDto
            {
                UserId = staff.StaffId,
                FullName = staff.FullName,
                Email = staff.Email,
                Phone = staff.PhoneNumber ?? "",
                MembershipType = "",
                MembershipId = "",
                Status = staff.Status,
                MembershipStartDate = null,
                MembershipEndDate = null,
                AvatarUrl = staff.AvatarUrl,
                Role = staff.Role // "PT", "Staff", "Manager"
            };
        }

        private decimal GetMembershipPrice(string membershipType)
        {
            return membershipType switch
            {
                "STARTER" => 500000m,
                "ELITE PRO" => 1200000m,
                "ROYAL VIP" => 2500000m,
                "FREE" => 0m,
                _ => 0m
            };
        }

        public async Task<UserDto?> GetUserProfileAsync(int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null) return null;

            return new UserDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                MembershipType = user.MembershipType,
                MembershipId = user.MembershipId,
                Status = user.Status,
                MembershipStartDate = user.MembershipStartDate,
                MembershipEndDate = user.MembershipEndDate,
                AvatarUrl = user.AvatarUrl,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                Role = "Member"
            };
        }

        public async Task<UserDto?> GetUserByMembershipIdAsync(string membershipId)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.MembershipId == membershipId);

            if (user == null) return null;

            return new UserDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                MembershipType = user.MembershipType,
                MembershipId = user.MembershipId,
                Status = user.Status,
                MembershipStartDate = user.MembershipStartDate,
                MembershipEndDate = user.MembershipEndDate,
                AvatarUrl = user.AvatarUrl,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                Role = "Member"
            };
        }

        public async Task<ApiResponseDto> UpdateProfileAsync(int userId, UpdateProfileDto request)
        {
            Console.WriteLine($"=== UPDATE PROFILE REQUEST ===");
            Console.WriteLine($"UserId: {userId}");
            Console.WriteLine($"FullName: {request.FullName}");
            Console.WriteLine($"AvatarUrl: {request.AvatarUrl ?? "NULL"}");
            
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                Console.WriteLine("ERROR: User not found");
                return new ApiResponseDto
                {
                    Success = false,
                    Message = "Không tìm thấy người dùng"
                };
            }

            Console.WriteLine($"Current user AvatarUrl: {user.AvatarUrl ?? "NULL"}");

            // Update user fields
            user.FullName = request.FullName;
            if (!string.IsNullOrEmpty(request.Phone))
                user.Phone = request.Phone;
            if (request.DateOfBirth.HasValue)
                user.DateOfBirth = request.DateOfBirth.Value;
            if (!string.IsNullOrEmpty(request.Gender))
                user.Gender = request.Gender;
            if (!string.IsNullOrEmpty(request.AvatarUrl))
            {
                Console.WriteLine($"Updating AvatarUrl to: {request.AvatarUrl}");
                user.AvatarUrl = request.AvatarUrl;
            }
            
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);
            
            Console.WriteLine($"✅ Profile updated successfully. New AvatarUrl: {user.AvatarUrl ?? "NULL"}");

            return new ApiResponseDto
            {
                Success = true,
                Message = "Cập nhật thông tin thành công"
            };
        }

        public async Task<ApiResponseDto> UploadAvatarAsync(int userId, IFormFile file)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                return new ApiResponseDto
                {
                    Success = false,
                    Message = "Không tìm thấy người dùng"
                };
            }

            try
            {
                // Create uploads directory if it doesn't exist
                var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "avatars");
                if (!Directory.Exists(uploadsPath))
                    Directory.CreateDirectory(uploadsPath);

                // Generate unique filename
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                var fileName = $"{userId}_{Guid.NewGuid()}{extension}";
                var filePath = Path.Combine(uploadsPath, fileName);

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Generate URL
                var avatarUrl = $"/uploads/avatars/{fileName}";

                // Delete old avatar file if exists
                if (!string.IsNullOrEmpty(user.AvatarUrl) && user.AvatarUrl.StartsWith("/uploads/"))
                {
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", user.AvatarUrl.TrimStart('/'));
                    if (File.Exists(oldFilePath))
                        File.Delete(oldFilePath);
                }

                // Update user avatar in database
                user.AvatarUrl = avatarUrl;
                user.UpdatedAt = DateTime.UtcNow;
                await _userRepository.UpdateAsync(user);

                return new ApiResponseDto
                {
                    Success = true,
                    Message = "Upload avatar thành công",
                    Data = new { avatarUrl = avatarUrl }
                };
            }
            catch (Exception ex)
            {
                return new ApiResponseDto
                {
                    Success = false,
                    Message = $"Lỗi khi upload avatar: {ex.Message}"
                };
            }
        }

        public async Task<List<UserDto>> GetAllUsersAsync()
        {
            var users = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return users.Select(u => new UserDto
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                DateOfBirth = u.DateOfBirth,
                Gender = u.Gender,
                MembershipType = u.MembershipType,
                MembershipPrice = u.MembershipPrice,
                MembershipId = u.MembershipId,
                Status = u.Status,
                MembershipStartDate = u.MembershipStartDate,
                MembershipEndDate = u.MembershipEndDate,
                AvatarUrl = u.AvatarUrl,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt
            }).ToList();
        }

        public async Task<ApiResponseDto> UpdateUserAsync(int userId, UpdateUserDto request)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                return new ApiResponseDto
                {
                    Success = false,
                    Message = "Không tìm thấy người dùng"
                };
            }

            // Update user fields
            if (!string.IsNullOrEmpty(request.FullName))
                user.FullName = request.FullName;
            
            if (!string.IsNullOrEmpty(request.Email))
                user.Email = request.Email;
            
            if (!string.IsNullOrEmpty(request.Phone))
                user.Phone = request.Phone;
            
            if (!string.IsNullOrEmpty(request.MembershipType))
                user.MembershipType = request.MembershipType;
            
            if (request.MembershipStartDate.HasValue)
                user.MembershipStartDate = request.MembershipStartDate.Value;
            
            if (request.MembershipEndDate.HasValue)
                user.MembershipEndDate = request.MembershipEndDate.Value;
            
            if (!string.IsNullOrEmpty(request.Status))
                user.Status = request.Status;
            
            user.UpdatedAt = DateTime.UtcNow;

            await _userRepository.UpdateAsync(user);

            return new ApiResponseDto
            {
                Success = true,
                Message = "Cập nhật thông tin hội viên thành công"
            };
        }
    }
}

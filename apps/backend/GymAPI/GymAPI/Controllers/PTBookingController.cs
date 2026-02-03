using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;
using GymAPI.DTOs;
using GymAPI.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace GymAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PTBookingController : ControllerBase
    {
        private readonly GymDbContext _context;
        private readonly IRatingService _ratingService;
        private readonly INotificationService _notificationService;

        public PTBookingController(
            GymDbContext context, 
            IRatingService ratingService,
            INotificationService notificationService)
        {
            _context = context;
            _ratingService = ratingService;
            _notificationService = notificationService;
        }

        // GET: api/PTBooking/trainers
        [HttpGet("trainers")]
        public async Task<ActionResult<IEnumerable<TrainerDto>>> GetTrainers()
        {
            var trainers = await _context.Trainers
                .Where(t => t.IsAvailable)
                .Select(t => new TrainerDto
                {
                    Id = t.Id,
                    StaffId = t.StaffId, // ✅ Include StaffId for availability mapping
                    Name = t.Name,
                    Specialization = t.Specialization,
                    Bio = t.Bio,
                    ImageUrl = t.ImageUrl,
                    YearsOfExperience = t.YearsOfExperience,
                    Rating = t.Rating,
                    IsAvailable = t.IsAvailable,
                    Certifications = t.Certifications,
                    Achievements = t.Achievements,
                    Languages = t.Languages,
                    TrainingStyle = t.TrainingStyle,
                    Expertise = t.Expertise,
                    Gender = t.Gender,
                    ExpertiseArea = t.ExpertiseArea,
                    PhoneNumber = t.PhoneNumber,
                    Email = t.Email,
                    SocialMedia = t.SocialMedia,
                    TotalClients = t.TotalClients,
                    SuccessStories = t.SuccessStories,
                    HourlyRate = t.HourlyRate
                })
                .ToListAsync();

            return Ok(trainers);
        }

        // GET: api/PTBooking/trainers/all (Admin - get all trainers including unavailable)
        [HttpGet("trainers/all")]
        public async Task<ActionResult<IEnumerable<TrainerDto>>> GetAllTrainers()
        {
            var trainers = await _context.Trainers
                .Select(t => new TrainerDto
                {
                    Id = t.Id,
                    StaffId = t.StaffId, // ✅ Include StaffId for availability mapping
                    Name = t.Name,
                    Specialization = t.Specialization,
                    Bio = t.Bio,
                    ImageUrl = t.ImageUrl,
                    YearsOfExperience = t.YearsOfExperience,
                    Rating = t.Rating,
                    IsAvailable = t.IsAvailable,
                    Certifications = t.Certifications,
                    Achievements = t.Achievements,
                    Languages = t.Languages,
                    TrainingStyle = t.TrainingStyle,
                    Expertise = t.Expertise,
                    Gender = t.Gender,
                    ExpertiseArea = t.ExpertiseArea,
                    PhoneNumber = t.PhoneNumber,
                    Email = t.Email,
                    SocialMedia = t.SocialMedia,
                    TotalClients = t.TotalClients,
                    SuccessStories = t.SuccessStories,
                    HourlyRate = t.HourlyRate
                })
                .ToListAsync();

            return Ok(trainers);
        }

        // POST: api/PTBooking/trainers (Create new trainer)
        [HttpPost("trainers")]
        public async Task<ActionResult<TrainerDto>> CreateTrainer([FromBody] CreateTrainerDto dto)
        {
            // Validate HourlyRate
            if (dto.HourlyRate.HasValue && dto.HourlyRate.Value <= 0)
            {
                return BadRequest(new { message = "Hourly rate must be a positive number" });
            }

            // ✅ Validate StaffId if provided
            if (dto.StaffId.HasValue)
            {
                var staff = await _context.Staff.FindAsync(dto.StaffId.Value);
                if (staff == null)
                {
                    return BadRequest(new { message = $"Staff với ID {dto.StaffId.Value} không tồn tại" });
                }
            }

            var trainer = new Trainer
            {
                Name = dto.Name,
                Specialization = dto.Specialization,
                Bio = dto.Bio ?? string.Empty,
                ImageUrl = dto.ImageUrl,
                YearsOfExperience = dto.YearsOfExperience,
                Rating = dto.Rating,
                IsAvailable = dto.IsAvailable,
                Certifications = dto.Certifications,
                Achievements = dto.Achievements,
                Languages = dto.Languages,
                TrainingStyle = dto.TrainingStyle,
                Expertise = dto.Expertise,
                Gender = dto.Gender,
                ExpertiseArea = dto.ExpertiseArea,
                PhoneNumber = dto.PhoneNumber,
                Email = dto.Email,
                SocialMedia = dto.SocialMedia,
                TotalClients = dto.TotalClients,
                SuccessStories = dto.SuccessStories,
                HourlyRate = dto.HourlyRate,
                StaffId = dto.StaffId // ✅ Set StaffId
            };

            _context.Trainers.Add(trainer);
            await _context.SaveChangesAsync();

            // ✅ Auto-link: Update Staff.TrainerId if StaffId was provided
            if (dto.StaffId.HasValue)
            {
                var staff = await _context.Staff.FindAsync(dto.StaffId.Value);
                if (staff != null)
                {
                    staff.TrainerId = trainer.Id;
                    staff.UpdatedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
            }

            var result = new TrainerDto
            {
                Id = trainer.Id,
                StaffId = trainer.StaffId,
                Name = trainer.Name,
                Specialization = trainer.Specialization,
                Bio = trainer.Bio,
                ImageUrl = trainer.ImageUrl,
                YearsOfExperience = trainer.YearsOfExperience,
                Rating = trainer.Rating,
                IsAvailable = trainer.IsAvailable,
                Certifications = trainer.Certifications,
                Achievements = trainer.Achievements,
                Languages = trainer.Languages,
                TrainingStyle = trainer.TrainingStyle,
                Expertise = trainer.Expertise,
                Gender = trainer.Gender,
                ExpertiseArea = trainer.ExpertiseArea,
                PhoneNumber = trainer.PhoneNumber,
                Email = trainer.Email,
                SocialMedia = trainer.SocialMedia,
                TotalClients = trainer.TotalClients,
                SuccessStories = trainer.SuccessStories,
                HourlyRate = trainer.HourlyRate
            };

            return CreatedAtAction(nameof(GetAllTrainers), new { id = trainer.Id }, result);
        }

        // PUT: api/PTBooking/trainers/{id}
        [HttpPut("trainers/{id}")]
        public async Task<IActionResult> UpdateTrainer(int id, [FromBody] UpdateTrainerDto dto)
        {
            // Validate HourlyRate
            if (dto.HourlyRate.HasValue && dto.HourlyRate.Value <= 0)
            {
                return BadRequest(new { message = "Hourly rate must be a positive number" });
            }

            var trainer = await _context.Trainers.FindAsync(id);
            if (trainer == null)
            {
                return NotFound("Trainer not found");
            }

            // Update fields
            if (!string.IsNullOrEmpty(dto.Name))
                trainer.Name = dto.Name;
            
            if (!string.IsNullOrEmpty(dto.Specialization))
                trainer.Specialization = dto.Specialization;
            
            if (!string.IsNullOrEmpty(dto.Bio))
                trainer.Bio = dto.Bio;
            
            if (!string.IsNullOrEmpty(dto.ImageUrl))
                trainer.ImageUrl = dto.ImageUrl;
            
            if (dto.YearsOfExperience.HasValue)
                trainer.YearsOfExperience = dto.YearsOfExperience.Value;
            
            if (dto.Rating.HasValue)
                trainer.Rating = dto.Rating.Value;
            
            if (dto.IsAvailable.HasValue)
                trainer.IsAvailable = dto.IsAvailable.Value;

            // ✅ Update new fields
            if (dto.Certifications != null)
                trainer.Certifications = dto.Certifications;
            
            if (dto.Achievements != null)
                trainer.Achievements = dto.Achievements;
            
            if (dto.Languages != null)
                trainer.Languages = dto.Languages;
            
            if (dto.TrainingStyle != null)
                trainer.TrainingStyle = dto.TrainingStyle;
            
            if (dto.Expertise != null)
                trainer.Expertise = dto.Expertise;
            
            if (dto.Gender != null)
                trainer.Gender = dto.Gender;
            
            if (dto.ExpertiseArea != null)
                trainer.ExpertiseArea = dto.ExpertiseArea;
            
            if (dto.PhoneNumber != null)
                trainer.PhoneNumber = dto.PhoneNumber;
            
            if (dto.Email != null)
                trainer.Email = dto.Email;
            
            if (dto.SocialMedia != null)
                trainer.SocialMedia = dto.SocialMedia;
            
            if (dto.TotalClients.HasValue)
                trainer.TotalClients = dto.TotalClients.Value;
            
            if (dto.SuccessStories.HasValue)
                trainer.SuccessStories = dto.SuccessStories.Value;

            // ✅ Update HourlyRate
            if (dto.HourlyRate.HasValue)
                trainer.HourlyRate = dto.HourlyRate.Value;

            // ✅ Update StaffId and auto-link
            if (dto.StaffId.HasValue)
            {
                // Validate StaffId exists
                var staff = await _context.Staff.FindAsync(dto.StaffId.Value);
                if (staff == null)
                {
                    return BadRequest(new { message = $"Staff với ID {dto.StaffId.Value} không tồn tại" });
                }

                // Remove old link if exists
                if (trainer.StaffId.HasValue)
                {
                    var oldStaff = await _context.Staff.FindAsync(trainer.StaffId.Value);
                    if (oldStaff != null)
                    {
                        oldStaff.TrainerId = null;
                        oldStaff.UpdatedAt = DateTime.UtcNow;
                    }
                }

                // Set new link
                trainer.StaffId = dto.StaffId.Value;
                staff.TrainerId = trainer.Id;
                staff.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/PTBooking/trainers/{id}
        [HttpDelete("trainers/{id}")]
        public async Task<IActionResult> DeleteTrainer(int id)
        {
            var trainer = await _context.Trainers.FindAsync(id);
            if (trainer == null)
            {
                return NotFound("Trainer not found");
            }

            // Check if trainer has any bookings
            var hasBookings = await _context.PTBookings.AnyAsync(b => b.TrainerId == id);
            if (hasBookings)
            {
                return BadRequest("Cannot delete trainer with existing bookings");
            }

            _context.Trainers.Remove(trainer);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // GET: api/PTBooking/my-bookings
        [HttpGet("my-bookings")]
        public async Task<ActionResult<IEnumerable<PTBookingDto>>> GetMyBookings()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            var bookings = await _context.PTBookings
                .Include(b => b.Trainer)
                .Include(b => b.User)
                .Include(b => b.Rating) // Include rating navigation property
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.BookingDate)
                .Select(b => new PTBookingDto
                {
                    Id = b.Id,
                    UserId = b.UserId,
                    UserName = b.User!.FullName,
                    TrainerId = b.TrainerId,
                    TrainerName = b.Trainer!.Name,
                    BookingDate = b.BookingDate,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    Status = b.Status,
                    Notes = b.Notes,
                    PhoneNumber = b.PhoneNumber,
                    HourlyRate = b.HourlyRate,
                    CreatedAt = b.CreatedAt,
                    HasRated = b.Rating != null, // Set HasRated flag based on whether rating exists
                    Rating = b.Rating != null ? new PTRatingDto // Include rating data if exists
                    {
                        Id = b.Rating.Id,
                        BookingId = b.Rating.BookingId,
                        Rating = b.Rating.Rating,
                        Review = b.Rating.Review,
                        CreatedAt = b.Rating.CreatedAt
                    } : null
                })
                .ToListAsync();

            return Ok(bookings);
        }

        // GET: api/PTBooking/all-bookings (Admin only)
        [HttpGet("all-bookings")]
        public async Task<ActionResult<IEnumerable<PTBookingDto>>> GetAllBookings()
        {
            var bookings = await _context.PTBookings
                .Include(b => b.Trainer)
                .Include(b => b.User)
                .OrderByDescending(b => b.BookingDate)
                .Select(b => new PTBookingDto
                {
                    Id = b.Id,
                    UserId = b.UserId,
                    UserName = b.User!.FullName,
                    TrainerId = b.TrainerId,
                    TrainerName = b.Trainer!.Name,
                    BookingDate = b.BookingDate,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    Status = b.Status,
                    Notes = b.Notes,
                    PhoneNumber = b.PhoneNumber,
                    HourlyRate = b.HourlyRate,
                    CreatedAt = b.CreatedAt
                })
                .ToListAsync();

            return Ok(bookings);
        }

        // GET: api/PTBooking/available-slots/{trainerId}
        [HttpGet("available-slots/{trainerId}")]
        public async Task<ActionResult<IEnumerable<AvailableSlotDto>>> GetAvailableSlots(int trainerId, [FromQuery] DateTime date)
        {
            var trainer = await _context.Trainers.FindAsync(trainerId);
            if (trainer == null)
            {
                return NotFound("Trainer not found");
            }

            // ✅ Check if trainer has StaffId mapping
            if (!trainer.StaffId.HasValue)
            {
                return Ok(new List<AvailableSlotDto>()); // No availability set yet
            }

            // ✅ Get Vietnam time (UTC+7)
            var vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vietnamTimeZone);

            // ✅ Convert input date to Vietnam timezone if it's UTC
            DateTime selectedDate;
            if (date.Kind == DateTimeKind.Utc)
            {
                selectedDate = TimeZoneInfo.ConvertTimeFromUtc(date, vietnamTimeZone);
            }
            else
            {
                selectedDate = date;
            }

            // ✅ Check if date is in the past (compare dates only, ignore time)
            if (selectedDate.Date < now.Date)
            {
                return BadRequest("Cannot book slots in the past");
            }

            // ✅ Get PT's availability for this day of week using StaffId (NOT trainerId!)
            var dayOfWeek = selectedDate.DayOfWeek;
            var availabilities = await _context.PTAvailabilities
                .Where(a => a.StaffId == trainer.StaffId.Value && a.DayOfWeek == dayOfWeek && a.IsAvailable)
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            // ✅ If no availability set, return empty list
            if (!availabilities.Any())
            {
                return Ok(new List<AvailableSlotDto>());
            }

            // Get all bookings for this trainer on this date (excluding cancelled)
            var existingBookings = await _context.PTBookings
                .Where(b => b.TrainerId == trainerId && 
                           b.BookingDate.Date == selectedDate.Date &&
                           b.Status != "Cancelled")
                .ToListAsync();

            // ✅ Generate time slots based on PT availability
            var slots = new List<AvailableSlotDto>();
            
            foreach (var availability in availabilities)
            {
                var currentTime = availability.StartTime;
                var endTime = availability.EndTime;

                while (currentTime < endTime)
                {
                    var slotEndTime = currentTime.Add(TimeSpan.FromHours(1));
                    if (slotEndTime > endTime) break;

                    // Check if slot is booked
                    var isBooked = existingBookings.Any(b => 
                        b.StartTime == currentTime && b.EndTime == slotEndTime);

                    // ✅ Check if slot is in the past (for today)
                    var isPast = false;
                    if (selectedDate.Date == now.Date)
                    {
                        var slotDateTime = selectedDate.Date + currentTime;
                        isPast = slotDateTime <= now;
                    }

                    // ✅ Only add slots that are not in the past
                    if (!isPast)
                    {
                        slots.Add(new AvailableSlotDto
                        {
                            Date = selectedDate.Date,
                            StartTime = currentTime,
                            EndTime = slotEndTime,
                            IsAvailable = !isBooked
                        });
                    }

                    currentTime = slotEndTime;
                }
            }

            return Ok(slots);
        }

        // POST: api/PTBooking
        [HttpPost]
        public async Task<ActionResult<PTBookingDto>> CreateBooking(CreatePTBookingDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            // Check if trainer exists
            var trainer = await _context.Trainers.FindAsync(dto.TrainerId);
            if (trainer == null)
            {
                return NotFound("Trainer not found");
            }

            // Check if slot is available
            var existingBooking = await _context.PTBookings
                .AnyAsync(b => b.TrainerId == dto.TrainerId &&
                              b.BookingDate.Date == dto.BookingDate.Date &&
                              b.StartTime < dto.EndTime &&
                              b.EndTime > dto.StartTime &&
                              b.Status != "Cancelled");

            if (existingBooking)
            {
                return BadRequest("This time slot is already booked");
            }

            var booking = new PTBooking
            {
                UserId = userId,
                TrainerId = dto.TrainerId,
                BookingDate = dto.BookingDate,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                Notes = dto.Notes,
                PhoneNumber = dto.PhoneNumber,
                Status = "Pending",
                HourlyRate = trainer.HourlyRate, // Copy trainer's current rate to booking (immutable)
                CreatedAt = DateTime.UtcNow
            };

            _context.PTBookings.Add(booking);
            await _context.SaveChangesAsync();

            // ✅ Send notification to admins about new PT booking
            Console.WriteLine($"🔔 [PTBookingController] Creating PT booking notification for BookingId={booking.Id}, UserId={userId}");
            try
            {
                await _notificationService.CreatePTBookingNotificationAsync(booking.Id, userId);
                Console.WriteLine($"✅ [PTBookingController] PT booking notification created successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [PTBookingController] Error creating PT booking notification: {ex.Message}");
            }

            // ✅ Send notification to PT about new booking
            Console.WriteLine($"🔔 [PTBookingController] Creating PT booking notification for trainer");
            try
            {
                await _notificationService.CreatePTBookingNotificationForTrainerAsync(booking.Id);
                Console.WriteLine($"✅ [PTBookingController] PT trainer notification created successfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [PTBookingController] Error creating PT trainer notification: {ex.Message}");
            }

            var result = await _context.PTBookings
                .Include(b => b.Trainer)
                .Include(b => b.User)
                .Where(b => b.Id == booking.Id)
                .Select(b => new PTBookingDto
                {
                    Id = b.Id,
                    UserId = b.UserId,
                    UserName = b.User!.FullName,
                    TrainerId = b.TrainerId,
                    TrainerName = b.Trainer!.Name,
                    BookingDate = b.BookingDate,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    Status = b.Status,
                    Notes = b.Notes,
                    PhoneNumber = b.PhoneNumber,
                    HourlyRate = b.HourlyRate,
                    CreatedAt = b.CreatedAt
                })
                .FirstOrDefaultAsync();

            return CreatedAtAction(nameof(GetMyBookings), new { id = booking.Id }, result);
        }

        // PUT: api/PTBooking/{id}/cancel
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            var booking = await _context.PTBookings
                .Include(b => b.Trainer)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);
                
            if (booking == null)
            {
                return NotFound();
            }

            if (booking.UserId != userId)
            {
                return Forbid();
            }

            // ✅ Get Vietnam time (UTC+7)
            var vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, vietnamTimeZone);

            // ✅ Check if booking is within 2 hours
            var bookingDateTime = booking.BookingDate.Date + booking.StartTime;
            var hoursUntilBooking = (bookingDateTime - now).TotalHours;

            if (hoursUntilBooking < 2)
            {
                return BadRequest(new { 
                    message = "Không thể hủy lịch trong vòng 2 giờ trước buổi tập",
                    hoursRemaining = Math.Round(hoursUntilBooking, 1)
                });
            }

            booking.Status = "Cancelled";
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // ✅ Send notification to PT about cancellation
            if (booking.Trainer?.StaffId.HasValue == true)
            {
                Console.WriteLine($"🔔 [PTBookingController] Sending cancellation notification to PT (StaffId={booking.Trainer.StaffId.Value})");
                try
                {
                    var userName = booking.User?.FullName ?? "Khách hàng";
                    var userAvatar = booking.User?.AvatarUrl;
                    
                    await _notificationService.SendNotificationToStaff(
                        staffId: booking.Trainer.StaffId.Value,
                        type: "pt_booking_cancelled",
                        title: "Lịch tập bị hủy",
                        message: $"{userName} đã hủy lịch tập - {booking.BookingDate:dd/MM/yyyy} {booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}",
                        link: "/staff/schedule",
                        actorName: userName,
                        actorAvatarUrl: userAvatar
                    );
                    Console.WriteLine($"✅ [PTBookingController] Cancellation notification sent successfully");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ [PTBookingController] Error sending cancellation notification: {ex.Message}");
                }
            }

            return NoContent();
        }

        // PUT: api/PTBooking/{id}/update-status (Admin only)
        [HttpPut("{id}/update-status")]
        public async Task<IActionResult> UpdateBookingStatus(int id, [FromBody] UpdateBookingStatusDto dto)
        {
            var booking = await _context.PTBookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            // Validate status
            var validStatuses = new[] { "Pending", "Confirmed", "Cancelled", "Completed" };
            if (!validStatuses.Contains(dto.Status))
            {
                return BadRequest("Invalid status");
            }

            booking.Status = dto.Status;
            booking.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/PTBooking/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBooking(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            var booking = await _context.PTBookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            if (booking.UserId != userId)
            {
                return Forbid();
            }

            _context.PTBookings.Remove(booking);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/PTBooking/{bookingId}/rate
        [HttpPost("{bookingId}/rate")]
        [Authorize]
        public async Task<ActionResult<RatingResponse>> RateBooking(int bookingId, [FromBody] RatingRequest request)
        {
            // Extract current user ID from claims
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            // Call RatingService.SaveRatingAsync
            var result = await _ratingService.SaveRatingAsync(
                bookingId, 
                userId, 
                request.Rating, 
                request.Review);

            // Return appropriate HTTP status codes based on result
            if (!result.Success)
            {
                // Determine appropriate status code based on error message
                if (result.Message.Contains("not found"))
                {
                    return NotFound(new RatingResponse
                    {
                        Success = false,
                        Message = result.Message
                    });
                }
                else if (result.Message.Contains("another member"))
                {
                    return StatusCode(403, new RatingResponse
                    {
                        Success = false,
                        Message = result.Message
                    });
                }
                else if (result.Message.Contains("already been rated"))
                {
                    return Conflict(new RatingResponse
                    {
                        Success = false,
                        Message = result.Message
                    });
                }
                else if (result.Message.Contains("between 1 and 5") || result.Message.Contains("completed"))
                {
                    return BadRequest(new RatingResponse
                    {
                        Success = false,
                        Message = result.Message
                    });
                }
                else
                {
                    // Generic error
                    return BadRequest(new RatingResponse
                    {
                        Success = false,
                        Message = result.Message
                    });
                }
            }

            // Return 200 OK for success
            return Ok(new RatingResponse
            {
                Success = true,
                Message = result.Message,
                NewAverageRating = result.NewAverageRating
            });
        }

        // GET: api/PTBooking/my-ratings (Staff/PT only - view their own ratings)
        [HttpGet("my-ratings")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<StaffRatingDto>>> GetMyRatings()
        {
            // Extract staff ID from claims (for staff users, NameIdentifier is StaffId)
            var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(staffIdClaim) || !int.TryParse(staffIdClaim, out int staffId))
            {
                return Unauthorized();
            }

            // Find staff record
            var staff = await _context.Staff.FirstOrDefaultAsync(s => s.StaffId == staffId);
            if (staff == null)
            {
                return NotFound(new { message = "Staff record not found" });
            }

            // Find trainer record linked to this staff
            var trainer = await _context.Trainers.FirstOrDefaultAsync(t => t.StaffId == staffId);
            if (trainer == null)
            {
                return NotFound(new { message = "Trainer record not found for current staff" });
            }

            // Get all ratings for this trainer
            var ratings = await _context.PTRatings
                .Include(r => r.Booking)
                    .ThenInclude(b => b!.User)
                .Where(r => r.TrainerId == trainer.Id)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new StaffRatingDto
                {
                    Id = r.Id,
                    BookingId = r.BookingId,
                    MemberName = r.Booking!.User!.FullName,
                    BookingDate = r.Booking.BookingDate,
                    StartTime = r.Booking.StartTime.ToString(@"hh\:mm"),
                    EndTime = r.Booking.EndTime.ToString(@"hh\:mm"),
                    Rating = r.Rating,
                    Review = r.Review,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            return Ok(ratings);
        }

        // GET: api/PTBooking/all-ratings (Admin only - view all PT ratings)
        [HttpGet("all-ratings")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<AdminRatingDto>>> GetAllRatings()
        {
            // Check if user is Admin or SuperAdmin
            var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;
            if (roleClaim != "Admin" && roleClaim != "SuperAdmin")
            {
                return Forbid();
            }

            // Get all ratings from all trainers
            var ratings = await _context.PTRatings
                .Include(r => r.Booking)
                    .ThenInclude(b => b!.User)
                .Include(r => r.Booking)
                    .ThenInclude(b => b!.Trainer)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new AdminRatingDto
                {
                    Id = r.Id,
                    BookingId = r.BookingId,
                    MemberName = r.Booking!.User!.FullName,
                    TrainerName = r.Booking!.Trainer!.Name,
                    TrainerId = r.TrainerId,
                    BookingDate = r.Booking.BookingDate,
                    StartTime = r.Booking.StartTime.ToString(@"hh\:mm"),
                    EndTime = r.Booking.EndTime.ToString(@"hh\:mm"),
                    Rating = r.Rating,
                    Review = r.Review,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            return Ok(ratings);
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;
using GymAPI.DTOs;

namespace GymAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PTAvailabilityController : ControllerBase
    {
        private readonly GymDbContext _context;

        public PTAvailabilityController(GymDbContext context)
        {
            _context = context;
        }

        // GET: api/PTAvailability/staff/{staffId}
        [HttpGet("staff/{staffId}")]
        public async Task<ActionResult<IEnumerable<PTAvailabilityDto>>> GetStaffAvailability(int staffId)
        {
            var availabilities = await _context.PTAvailabilities
                .Include(a => a.Staff)
                .Where(a => a.StaffId == staffId)
                .OrderBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new PTAvailabilityDto
                {
                    Id = a.Id,
                    StaffId = a.StaffId,
                    StaffName = a.Staff != null ? a.Staff.FullName : "",
                    DayOfWeek = a.DayOfWeek,
                    DayOfWeekName = a.DayOfWeek.ToString(),
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    StartTimeFormatted = a.StartTime.ToString(@"hh\:mm"),
                    EndTimeFormatted = a.EndTime.ToString(@"hh\:mm"),
                    IsAvailable = a.IsAvailable
                })
                .ToListAsync();

            return Ok(availabilities);
        }

        // GET: api/PTAvailability/staff/{staffId}/day/{dayOfWeek}
        [HttpGet("staff/{staffId}/day/{dayOfWeek}")]
        public async Task<ActionResult<IEnumerable<PTAvailabilityDto>>> GetStaffAvailabilityByDay(int staffId, DayOfWeek dayOfWeek)
        {
            var availabilities = await _context.PTAvailabilities
                .Include(a => a.Staff)
                .Where(a => a.StaffId == staffId && a.DayOfWeek == dayOfWeek)
                .OrderBy(a => a.StartTime)
                .Select(a => new PTAvailabilityDto
                {
                    Id = a.Id,
                    StaffId = a.StaffId,
                    StaffName = a.Staff != null ? a.Staff.FullName : "",
                    DayOfWeek = a.DayOfWeek,
                    DayOfWeekName = a.DayOfWeek.ToString(),
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    StartTimeFormatted = a.StartTime.ToString(@"hh\:mm"),
                    EndTimeFormatted = a.EndTime.ToString(@"hh\:mm"),
                    IsAvailable = a.IsAvailable
                })
                .ToListAsync();

            return Ok(availabilities);
        }

        // GET: api/PTAvailability/available-slots?staffId=1&date=2026-01-27
        [HttpGet("available-slots")]
        public async Task<ActionResult<PTAvailableSlotDto>> GetAvailableSlots([FromQuery] int staffId, [FromQuery] DateTime date)
        {
            Console.WriteLine($"🔵 GetAvailableSlots called:");
            Console.WriteLine($"  - staffId: {staffId}");
            Console.WriteLine($"  - date: {date:yyyy-MM-dd}");
            Console.WriteLine($"  - dayOfWeek: {date.DayOfWeek} ({(int)date.DayOfWeek})");
            
            var dayOfWeek = date.DayOfWeek;

            // Get PT's availability for this day
            var availabilities = await _context.PTAvailabilities
                .Include(a => a.Staff)
                .Where(a => a.StaffId == staffId && a.DayOfWeek == dayOfWeek && a.IsAvailable)
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            Console.WriteLine($"  - Found {availabilities.Count} availability records");
            foreach (var avail in availabilities)
            {
                Console.WriteLine($"    • {avail.DayOfWeek} ({(int)avail.DayOfWeek}): {avail.StartTime} - {avail.EndTime}");
            }

            if (!availabilities.Any())
            {
                Console.WriteLine($"  ⚠️ No availability found for StaffId={staffId} on {dayOfWeek}");
                return Ok(new PTAvailableSlotDto
                {
                    StaffId = staffId,
                    Date = date,
                    AvailableSlots = new List<TimeSlot>()
                });
            }

            // Get existing bookings for this date
            var existingBookings = await _context.PTBookings
                .Where(b => b.TrainerId == staffId && b.BookingDate.Date == date.Date)
                .ToListAsync();

            // Generate time slots
            var timeSlots = new List<TimeSlot>();

            foreach (var availability in availabilities)
            {
                var currentTime = availability.StartTime;
                var endTime = availability.EndTime;

                while (currentTime < endTime)
                {
                    var slotEndTime = currentTime.Add(TimeSpan.FromHours(1));
                    if (slotEndTime > endTime) break;

                    // Check if this slot is already booked
                    var isBooked = existingBookings.Any(b =>
                        b.StartTime == currentTime && b.EndTime == slotEndTime);

                    timeSlots.Add(new TimeSlot
                    {
                        StartTime = currentTime,
                        EndTime = slotEndTime,
                        StartTimeFormatted = currentTime.ToString(@"hh\:mm"),
                        EndTimeFormatted = slotEndTime.ToString(@"hh\:mm"),
                        IsBooked = isBooked
                    });

                    currentTime = slotEndTime;
                }
            }

            var staff = await _context.Staff.FindAsync(staffId);
            
            Console.WriteLine($"  - Staff found: {staff?.FullName ?? "NULL"}");
            Console.WriteLine($"  - Generated {timeSlots.Count} time slots");

            return Ok(new PTAvailableSlotDto
            {
                StaffId = staffId,
                StaffName = staff?.FullName ?? "",
                Date = date,
                AvailableSlots = timeSlots
            });
        }

        // POST: api/PTAvailability
        [HttpPost]
        public async Task<ActionResult<PTAvailabilityDto>> CreateAvailability(CreatePTAvailabilityDto dto)
        {
            // Validate time range
            if (dto.StartTime >= dto.EndTime)
            {
                return BadRequest(new { message = "Giờ bắt đầu phải nhỏ hơn giờ kết thúc" });
            }

            // Check for overlapping times
            var overlapping = await _context.PTAvailabilities
                .Where(a => a.StaffId == dto.StaffId && a.DayOfWeek == dto.DayOfWeek)
                .Where(a => (dto.StartTime < a.EndTime && dto.EndTime > a.StartTime))
                .AnyAsync();

            if (overlapping)
            {
                return BadRequest(new { message = "Khung giờ này bị trùng với lịch rảnh khác" });
            }

            var availability = new PTAvailability
            {
                StaffId = dto.StaffId,
                DayOfWeek = dto.DayOfWeek,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                IsAvailable = dto.IsAvailable,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.PTAvailabilities.Add(availability);
            await _context.SaveChangesAsync();

            var staff = await _context.Staff.FindAsync(dto.StaffId);

            var result = new PTAvailabilityDto
            {
                Id = availability.Id,
                StaffId = availability.StaffId,
                StaffName = staff?.FullName ?? "",
                DayOfWeek = availability.DayOfWeek,
                DayOfWeekName = availability.DayOfWeek.ToString(),
                StartTime = availability.StartTime,
                EndTime = availability.EndTime,
                StartTimeFormatted = availability.StartTime.ToString(@"hh\:mm"),
                EndTimeFormatted = availability.EndTime.ToString(@"hh\:mm"),
                IsAvailable = availability.IsAvailable
            };

            return CreatedAtAction(nameof(GetStaffAvailability), new { staffId = availability.StaffId }, result);
        }

        // PUT: api/PTAvailability/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAvailability(int id, UpdatePTAvailabilityDto dto)
        {
            var availability = await _context.PTAvailabilities.FindAsync(id);

            if (availability == null)
            {
                return NotFound(new { message = "Không tìm thấy lịch rảnh" });
            }

            // Validate time range
            if (dto.StartTime >= dto.EndTime)
            {
                return BadRequest(new { message = "Giờ bắt đầu phải nhỏ hơn giờ kết thúc" });
            }

            // Check for overlapping times (excluding current record)
            var overlapping = await _context.PTAvailabilities
                .Where(a => a.Id != id && a.StaffId == availability.StaffId && a.DayOfWeek == availability.DayOfWeek)
                .Where(a => (dto.StartTime < a.EndTime && dto.EndTime > a.StartTime))
                .AnyAsync();

            if (overlapping)
            {
                return BadRequest(new { message = "Khung giờ này bị trùng với lịch rảnh khác" });
            }

            availability.StartTime = dto.StartTime;
            availability.EndTime = dto.EndTime;
            availability.IsAvailable = dto.IsAvailable;
            availability.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Cập nhật lịch rảnh thành công" });
        }

        // DELETE: api/PTAvailability/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAvailability(int id)
        {
            var availability = await _context.PTAvailabilities.FindAsync(id);

            if (availability == null)
            {
                return NotFound(new { message = "Không tìm thấy lịch rảnh" });
            }

            _context.PTAvailabilities.Remove(availability);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Xóa lịch rảnh thành công" });
        }

        // GET: api/PTAvailability/all-trainers
        [HttpGet("all-trainers")]
        public async Task<ActionResult<IEnumerable<object>>> GetAllTrainersAvailability()
        {
            var trainers = await _context.Staff
                .Where(s => s.Role == "Trainer")
                .Select(s => new
                {
                    s.StaffId,
                    s.FullName,
                    s.Email,
                    s.PhoneNumber,
                    HasAvailability = _context.PTAvailabilities.Any(a => a.StaffId == s.StaffId)
                })
                .ToListAsync();

            return Ok(trainers);
        }

        // GET: api/PTAvailability/all
        // Get all PT availabilities (for SuperAdmin)
        [HttpGet("all")]
        public async Task<ActionResult<IEnumerable<PTAvailabilityDto>>> GetAllAvailabilities()
        {
            var availabilities = await _context.PTAvailabilities
                .Include(a => a.Staff)
                .OrderBy(a => a.Staff.FullName)
                .ThenBy(a => a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .Select(a => new PTAvailabilityDto
                {
                    Id = a.Id,
                    StaffId = a.StaffId,
                    StaffName = a.Staff != null ? a.Staff.FullName : "",
                    DayOfWeek = a.DayOfWeek,
                    DayOfWeekName = a.DayOfWeek.ToString(),
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    StartTimeFormatted = a.StartTime.ToString(@"hh\:mm"),
                    EndTimeFormatted = a.EndTime.ToString(@"hh\:mm"),
                    IsAvailable = a.IsAvailable
                })
                .ToListAsync();

            return Ok(availabilities);
        }
    }
}

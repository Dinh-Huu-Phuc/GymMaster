using System.IO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    public class FileController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<FileController> _logger;

        public FileController(IWebHostEnvironment env, ILogger<FileController> logger)
        {
            _env = env;
            _logger = logger;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadFile(IFormFile file)
        {
            try
            {
                _logger.LogInformation("📤 Upload request received");

                if (file == null || file.Length == 0)
                {
                    _logger.LogWarning("❌ No file in request");
                    return BadRequest(new { message = "No file uploaded" });
                }

                _logger.LogInformation(
                    $"📁 File: {file.FileName}, Type: {file.ContentType}, Size: {file.Length} bytes"
                );

                // Validate file type
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    _logger.LogWarning($"❌ Invalid file type: {extension}");
                    return BadRequest(
                        new { message = "Invalid file type. Only images are allowed." }
                    );
                }

                // Validate file size (max 5MB)
                if (file.Length > 5 * 1024 * 1024)
                {
                    _logger.LogWarning($"❌ File too large: {file.Length} bytes");
                    return BadRequest(new { message = "File size exceeds 5MB limit" });
                }

                // Create uploads directory if it doesn't exist
                var uploadsPath = Path.Combine(_env.WebRootPath, "uploads");
                if (!Directory.Exists(uploadsPath))
                {
                    Directory.CreateDirectory(uploadsPath);
                    _logger.LogInformation($"📁 Created uploads directory: {uploadsPath}");
                }

                // Generate unique filename
                var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                var filePath = Path.Combine(uploadsPath, uniqueFileName);

                _logger.LogInformation($"💾 Saving to: {filePath}");

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                _logger.LogInformation($"✅ File saved successfully");

                // Return URL - static files are served from /uploads directly
                var fileUrl = $"{Request.Scheme}://{Request.Host}/uploads/{uniqueFileName}";

                _logger.LogInformation($"🔗 File URL: {fileUrl}");

                return Ok(new { url = fileUrl, fileName = uniqueFileName });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Error uploading file");
                return StatusCode(
                    500,
                    new { message = "Error uploading file", error = ex.Message }
                );
            }
        }

        [HttpPost("upload-post-image")]
        public async Task<IActionResult> UploadPostImage(IFormFile file)
        {
            try
            {
                _logger.LogInformation("📤 Post image upload request received");

                if (file == null || file.Length == 0)
                {
                    _logger.LogWarning("❌ No file in request");
                    return BadRequest(new { message = "No file uploaded" });
                }

                _logger.LogInformation(
                    $"📁 File: {file.FileName}, Type: {file.ContentType}, Size: {file.Length} bytes"
                );

                // Validate file type
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    _logger.LogWarning($"❌ Invalid file type: {extension}");
                    return BadRequest(
                        new { message = "Invalid file type. Only images are allowed." }
                    );
                }

                // Validate file size (max 10MB for post images)
                if (file.Length > 10 * 1024 * 1024)
                {
                    _logger.LogWarning($"❌ File too large: {file.Length} bytes");
                    return BadRequest(new { message = "File size exceeds 10MB limit" });
                }

                // Create uploads/posts directory if it doesn't exist
                var uploadsPath = Path.Combine(_env.WebRootPath, "uploads", "posts");
                if (!Directory.Exists(uploadsPath))
                {
                    Directory.CreateDirectory(uploadsPath);
                    _logger.LogInformation($"📁 Created posts directory: {uploadsPath}");
                }

                // Generate unique filename with timestamp
                var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
                var uniqueFileName = $"post_{timestamp}_{Guid.NewGuid()}{extension}";
                var filePath = Path.Combine(uploadsPath, uniqueFileName);

                _logger.LogInformation($"💾 Saving to: {filePath}");

                // Save file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                _logger.LogInformation($"✅ Post image saved successfully");

                // Return relative URL (frontend will handle full URL)
                var relativeUrl = $"/uploads/posts/{uniqueFileName}";

                _logger.LogInformation($"🔗 Relative URL: {relativeUrl}");

                return Ok(new { url = relativeUrl, fileName = uniqueFileName });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Error uploading post image");
                return StatusCode(
                    500,
                    new { message = "Error uploading post image", error = ex.Message }
                );
            }
        }
    }
}

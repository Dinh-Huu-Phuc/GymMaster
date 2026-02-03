using System.Security.Claims;
using GymAPI.Data;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PostsController : ControllerBase
    {
        private readonly GymDbContext _context;
        private readonly INotificationService _notificationService;
        private readonly ILogger<PostsController> _logger;

        public PostsController(
            GymDbContext context,
            INotificationService notificationService,
            ILogger<PostsController> logger
        )
        {
            _context = context;
            _notificationService = notificationService;
            _logger = logger;
        }

        private int? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out var userId))
            {
                return userId;
            }
            return null;
        }

        // GET: api/Posts
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PostDto>>> GetPosts(
            [FromQuery] string? category = null,
            [FromQuery] bool? featured = null,
            [FromQuery] string? status = null, // For admin: filter by status
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10
        )
        {
            var currentUserId = GetCurrentUserId();

            var query = _context.Posts.AsQueryable();

            // ✅ Check if user is admin/staff
            var isAdmin =
                User.IsInRole("Admin")
                || User.IsInRole("SuperAdmin")
                || User.IsInRole("Manager")
                || User.IsInRole("Staff");

            // 🔍 DEBUG: Log user info
            Console.WriteLine(
                $"🔍 [GetPosts] User authenticated: {User.Identity?.IsAuthenticated}"
            );
            Console.WriteLine($"🔍 [GetPosts] User name: {User.Identity?.Name}");
            Console.WriteLine(
                $"🔍 [GetPosts] User roles: {string.Join(", ", User.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value))}"
            );
            Console.WriteLine($"🔍 [GetPosts] IsAdmin: {isAdmin}");
            Console.WriteLine($"🔍 [GetPosts] Category filter: {category ?? "null"}");
            Console.WriteLine($"🔍 [GetPosts] Status filter: {status ?? "null"}");

            if (isAdmin && !string.IsNullOrEmpty(status))
            {
                // Admin can filter by specific status
                query = query.Where(p => p.Status == status);
                Console.WriteLine($"🔍 [GetPosts] Admin filtering by status: {status}");
            }
            else if (isAdmin)
            {
                // Admin without status filter sees all posts (for admin panel)
                // No additional filter needed
                Console.WriteLine($"🔍 [GetPosts] Admin sees ALL posts (no status filter)");
            }
            else
            {
                // ✅ Regular users (non-admin) ONLY see approved AND published posts
                query = query.Where(p => p.Status == "Approved" && p.IsPublished);
                Console.WriteLine(
                    $"🔍 [GetPosts] Regular user - filtering to Approved + Published only"
                );
            }

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category == category);
            }

            if (featured.HasValue)
            {
                query = query.Where(p => p.IsFeatured == featured.Value);
            }

            var posts = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new PostDto
                {
                    Id = p.Id,
                    Title = p.Title,
                    Summary = p.Summary,
                    Content = p.Content,
                    ImageUrl = p.ImageUrl,
                    Category = p.Category,
                    Author = p.Author,
                    AuthorAvatarUrl = _context
                        .Users.Where(u => u.FullName == p.Author)
                        .Select(u => u.AvatarUrl)
                        .FirstOrDefault(),
                    ViewCount = p.ViewCount,
                    IsPublished = p.IsPublished,
                    IsFeatured = p.IsFeatured,
                    Tags = p.Tags,
                    Status = p.Status,
                    ApprovedBy = p.ApprovedBy,
                    ApprovedAt = p.ApprovedAt,
                    CreatedAt = p.CreatedAt,
                    PublishedAt = p.PublishedAt,
                    LikeCount = p.Likes.Count,
                    CommentCount = p.Comments.Count,
                    IsLikedByCurrentUser =
                        currentUserId.HasValue && p.Likes.Any(l => l.UserId == currentUserId.Value),
                })
                .ToListAsync();

            return Ok(posts);
        }

        // GET: api/Posts/5
        [HttpGet("{id}")]
        public async Task<ActionResult<PostDto>> GetPost(int id)
        {
            var currentUserId = GetCurrentUserId();

            var post = await _context
                .Posts.Include(p => p.Likes)
                .Include(p => p.Comments)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            // ✅ Check if user is admin/staff
            var isAdmin =
                User.IsInRole("Admin")
                || User.IsInRole("SuperAdmin")
                || User.IsInRole("Manager")
                || User.IsInRole("Staff");

            // ✅ Non-admin users can only view approved AND published posts
            if (!isAdmin && (post.Status != "Approved" || !post.IsPublished))
            {
                return NotFound(); // Return 404 to hide the existence of the post
            }

            // Increment view count
            post.ViewCount++;
            await _context.SaveChangesAsync();

            var postDto = new PostDto
            {
                Id = post.Id,
                Title = post.Title,
                Summary = post.Summary,
                Content = post.Content,
                ImageUrl = post.ImageUrl,
                Category = post.Category,
                Author = post.Author,
                ViewCount = post.ViewCount,
                IsPublished = post.IsPublished,
                IsFeatured = post.IsFeatured,
                Tags = post.Tags,
                CreatedAt = post.CreatedAt,
                PublishedAt = post.PublishedAt,
                LikeCount = post.Likes.Count,
                CommentCount = post.Comments.Count,
                IsLikedByCurrentUser =
                    currentUserId.HasValue && post.Likes.Any(l => l.UserId == currentUserId.Value),
            };

            return Ok(postDto);
        }

        // POST: api/Posts
        [Authorize]
        [HttpPost]
        public async Task<ActionResult<PostDto>> CreatePost(CreatePostDto dto)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            // ✅ Check if user is admin/staff - they can publish immediately
            var isAdmin =
                User.IsInRole("Admin")
                || User.IsInRole("SuperAdmin")
                || User.IsInRole("Manager")
                || User.IsInRole("Staff");

            var post = new Post
            {
                Title = dto.Title,
                Summary = dto.Summary,
                Content = dto.Content,
                ImageUrl = dto.ImageUrl,
                Category = dto.Category,
                Author = dto.Author,
                IsPublished = isAdmin ? dto.IsPublished : false, // ✅ User posts are NOT published until approved
                IsFeatured = dto.IsFeatured,
                Tags = dto.Tags,
                Status = isAdmin ? "Approved" : "Pending", // ✅ Admin posts auto-approved, user posts need approval
                ApprovedBy = isAdmin ? userId.Value : null,
                ApprovedAt = isAdmin ? DateTime.UtcNow : null,
                CreatedAt = DateTime.UtcNow,
                PublishedAt = (isAdmin && dto.IsPublished) ? DateTime.UtcNow : null,
            };

            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            // ✅ Create notification for admins if post is pending
            Console.WriteLine(
                $"🔍 [PostsController] Post created - IsAdmin: {isAdmin}, Status: {post.Status}, PostId: {post.Id}"
            );

            if (!isAdmin && post.Status == "Pending")
            {
                Console.WriteLine(
                    $"🔔 [PostsController] Creating post pending notification for PostId={post.Id}, AuthorUserId={userId.Value}"
                );
                try
                {
                    await _notificationService.CreatePostPendingNotificationAsync(
                        post.Id,
                        userId.Value
                    );
                    Console.WriteLine(
                        $"✅ [PostsController] Post pending notification created successfully"
                    );
                }
                catch (Exception ex)
                {
                    // Log error but don't fail the post creation
                    Console.WriteLine(
                        $"❌ [PostsController] Error creating post pending notification: {ex.Message}"
                    );
                    Console.WriteLine($"❌ [PostsController] Stack trace: {ex.StackTrace}");
                }
            }
            else
            {
                Console.WriteLine(
                    $"⏭️ [PostsController] Skipping notification - IsAdmin: {isAdmin}, Status: {post.Status}"
                );
            }

            var postDto = new PostDto
            {
                Id = post.Id,
                Title = post.Title,
                Summary = post.Summary,
                Content = post.Content,
                ImageUrl = post.ImageUrl,
                Category = post.Category,
                Author = post.Author,
                ViewCount = post.ViewCount,
                IsPublished = post.IsPublished,
                IsFeatured = post.IsFeatured,
                Tags = post.Tags,
                Status = post.Status,
                ApprovedBy = post.ApprovedBy,
                ApprovedAt = post.ApprovedAt,
                CreatedAt = post.CreatedAt,
                PublishedAt = post.PublishedAt,
                LikeCount = 0,
                CommentCount = 0,
                IsLikedByCurrentUser = false,
            };

            return CreatedAtAction(nameof(GetPost), new { id = post.Id }, postDto);
        }

        // PUT: api/Posts/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdatePost(int id, UpdatePostDto dto)
        {
            var post = await _context.Posts.FindAsync(id);

            if (post == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrEmpty(dto.Title))
                post.Title = dto.Title;
            if (!string.IsNullOrEmpty(dto.Summary))
                post.Summary = dto.Summary;
            if (!string.IsNullOrEmpty(dto.Content))
                post.Content = dto.Content;
            if (dto.ImageUrl != null)
                post.ImageUrl = dto.ImageUrl;
            if (!string.IsNullOrEmpty(dto.Category))
                post.Category = dto.Category;
            if (!string.IsNullOrEmpty(dto.Author))
                post.Author = dto.Author;
            if (dto.IsPublished.HasValue)
                post.IsPublished = dto.IsPublished.Value;
            if (dto.IsFeatured.HasValue)
                post.IsFeatured = dto.IsFeatured.Value;
            if (dto.Tags != null)
                post.Tags = dto.Tags;

            post.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Posts/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,SuperAdmin,Manager")]
        public async Task<IActionResult> DeletePost(int id)
        {
            try
            {
                _logger.LogInformation("Admin attempting to delete post with ID: {PostId}", id);

                var post = await _context.Posts.FindAsync(id);

                if (post == null)
                {
                    _logger.LogWarning("Post with ID {PostId} not found for deletion", id);
                    return NotFound(new { error = "Post not found", statusCode = 404 });
                }

                _context.Posts.Remove(post);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Post with ID {PostId} successfully deleted by admin", id);
                return NoContent();
            }
            catch (DbUpdateException ex)
            {
                // Check for foreign key constraint violations
                var innerException = ex.InnerException?.Message ?? ex.Message;

                if (
                    innerException.Contains(
                        "FOREIGN KEY constraint",
                        StringComparison.OrdinalIgnoreCase
                    )
                    || innerException.Contains("FK_", StringComparison.OrdinalIgnoreCase)
                    || innerException.Contains(
                        "REFERENCE constraint",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    _logger.LogWarning(
                        ex,
                        "Foreign key constraint violation when deleting post with ID: {PostId}",
                        id
                    );
                    return StatusCode(
                        409,
                        new
                        {
                            error = "Cannot delete post because it has related data (likes, comments, or other references). Please remove related data first.",
                            statusCode = 409,
                        }
                    );
                }

                // Other database update exceptions
                _logger.LogError(
                    ex,
                    "Database error occurred while deleting post with ID: {PostId}",
                    id
                );
                return StatusCode(
                    500,
                    new
                    {
                        error = "A database error occurred while deleting the post",
                        statusCode = 500,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting post with ID: {PostId}", id);
                return StatusCode(
                    500,
                    new { error = "An error occurred while deleting the post", statusCode = 500 }
                );
            }
        }

        // GET: api/Posts/categories
        [HttpGet("categories")]
        public async Task<ActionResult<IEnumerable<string>>> GetCategories()
        {
            var categories = await _context
                .Posts.Where(p => p.Status == "Approved" && p.IsPublished) // ✅ Only show categories from approved posts
                .Select(p => p.Category)
                .Distinct()
                .ToListAsync();

            return Ok(categories);
        }

        // POST: api/Posts/5/like
        [Authorize]
        [HttpPost("{id}/like")]
        public async Task<ActionResult> LikePost(int id)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            var post = await _context.Posts.FindAsync(id);
            if (post == null)
            {
                return NotFound();
            }

            var existingLike = await _context.PostLikes.FirstOrDefaultAsync(l =>
                l.PostId == id && l.UserId == userId.Value
            );

            if (existingLike != null)
            {
                // Unlike
                _context.PostLikes.Remove(existingLike);
                await _context.SaveChangesAsync();
                return Ok(
                    new
                    {
                        liked = false,
                        likeCount = await _context.PostLikes.CountAsync(l => l.PostId == id),
                    }
                );
            }

            // Like
            var like = new PostLike
            {
                PostId = id,
                UserId = userId.Value,
                CreatedAt = DateTime.UtcNow,
            };

            _context.PostLikes.Add(like);
            await _context.SaveChangesAsync();

            Console.WriteLine(
                $"🔔 [PostsController] Like saved. PostId={id}, UserId={userId.Value}"
            );

            // ✅ Create notification for post author
            try
            {
                Console.WriteLine($"🔔 [PostsController] Calling CreateLikeNotificationAsync...");
                await _notificationService.CreateLikeNotificationAsync(id, userId.Value);
                Console.WriteLine(
                    $"🔔 [PostsController] CreateLikeNotificationAsync completed successfully"
                );
            }
            catch (Exception ex)
            {
                // Log error but don't fail the like action
                Console.WriteLine(
                    $"❌ [PostsController] Error creating like notification: {ex.Message}"
                );
                Console.WriteLine($"❌ [PostsController] Stack trace: {ex.StackTrace}");
            }

            return Ok(
                new
                {
                    liked = true,
                    likeCount = await _context.PostLikes.CountAsync(l => l.PostId == id),
                }
            );
        }

        // GET: api/Posts/5/comments
        [HttpGet("{id}/comments")]
        public async Task<ActionResult<IEnumerable<PostCommentDto>>> GetComments(int id)
        {
            var comments = await _context
                .PostComments.Where(c => c.PostId == id)
                .Include(c => c.User)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new PostCommentDto
                {
                    Id = c.Id,
                    PostId = c.PostId,
                    UserId = c.UserId,
                    UserName = c.User.FullName,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt,
                })
                .ToListAsync();

            return Ok(comments);
        }

        // POST: api/Posts/5/comments
        [Authorize]
        [HttpPost("{id}/comments")]
        public async Task<ActionResult<PostCommentDto>> CreateComment(int id, CreateCommentDto dto)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            var post = await _context.Posts.FindAsync(id);
            if (post == null)
            {
                return NotFound();
            }

            var comment = new PostComment
            {
                PostId = id,
                UserId = userId.Value,
                Content = dto.Content,
                CreatedAt = DateTime.UtcNow,
            };

            _context.PostComments.Add(comment);
            await _context.SaveChangesAsync();

            Console.WriteLine(
                $"🔔 [PostsController] Comment saved. PostId={id}, CommentId={comment.Id}, UserId={userId.Value}"
            );

            var user = await _context.Users.FindAsync(userId.Value);

            // ✅ Create notification for post author
            try
            {
                Console.WriteLine(
                    $"🔔 [PostsController] Calling CreateCommentNotificationAsync..."
                );
                await _notificationService.CreateCommentNotificationAsync(
                    id,
                    comment.Id,
                    userId.Value
                );
                Console.WriteLine(
                    $"🔔 [PostsController] CreateCommentNotificationAsync completed successfully"
                );
            }
            catch (Exception ex)
            {
                // Log error but don't fail the comment action
                Console.WriteLine(
                    $"❌ [PostsController] Error creating comment notification: {ex.Message}"
                );
                Console.WriteLine($"❌ [PostsController] Stack trace: {ex.StackTrace}");
            }

            var commentDto = new PostCommentDto
            {
                Id = comment.Id,
                PostId = comment.PostId,
                UserId = comment.UserId,
                UserName = user?.FullName ?? "Unknown",
                Content = comment.Content,
                CreatedAt = comment.CreatedAt,
                UpdatedAt = comment.UpdatedAt,
            };

            return CreatedAtAction(nameof(GetComments), new { id = post.Id }, commentDto);
        }

        // DELETE: api/Posts/comments/5
        [Authorize]
        [HttpDelete("comments/{commentId}")]
        public async Task<IActionResult> DeleteComment(int commentId)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            var comment = await _context.PostComments.FindAsync(commentId);
            if (comment == null)
            {
                return NotFound();
            }

            // Only allow user to delete their own comments
            if (comment.UserId != userId.Value)
            {
                return Forbid();
            }

            _context.PostComments.Remove(comment);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // GET: api/Posts/leaderboard
        [HttpGet("leaderboard")]
        public async Task<ActionResult<IEnumerable<LeaderboardDto>>> GetLeaderboard(
            [FromQuery] int top = 10
        )
        {
            try
            {
                // ✅ Rank users by total likes received on their posts
                var leaderboard = await _context
                    .Users.Select(u => new
                    {
                        UserId = u.UserId,
                        FullName = u.FullName,
                        AvatarUrl = u.AvatarUrl,
                        MembershipId = u.MembershipId,
                        // ✅ Count likes received on user's posts (not likes given by user)
                        LikesReceived = _context
                            .Posts.Where(p => p.Author == u.FullName && p.Status == "Approved")
                            .SelectMany(p => p.Likes)
                            .Count(),
                        // Count posts created by user
                        PostCount = _context.Posts.Count(p =>
                            p.Author == u.FullName && p.Status == "Approved"
                        ),
                        // Count comments received on user's posts
                        CommentsReceived = _context
                            .Posts.Where(p => p.Author == u.FullName && p.Status == "Approved")
                            .SelectMany(p => p.Comments)
                            .Count(),
                    })
                    .Where(u => u.LikesReceived > 0) // Only users who received likes
                    .OrderByDescending(u => u.LikesReceived) // ✅ Sort by likes received (descending)
                    .ThenByDescending(u => u.PostCount) // Secondary sort by post count
                    .Take(top)
                    .ToListAsync();

                // Map to DTO
                var result = leaderboard
                    .Select(u => new LeaderboardDto
                    {
                        UserId = u.UserId,
                        FullName = u.FullName,
                        AvatarUrl = u.AvatarUrl,
                        MembershipId = u.MembershipId,
                        LikeCount = u.LikesReceived, // ✅ This is now likes RECEIVED
                        CommentCount = u.CommentsReceived, // Comments received on their posts
                        Points = u.LikesReceived, // ✅ Points = total likes received
                    })
                    .ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting leaderboard");
                return BadRequest(new { message = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        // PUT: api/Posts/5/approve (Admin only)
        [Authorize(Roles = "Admin,SuperAdmin,Manager,Staff")]
        [HttpPut("{id}/approve")]
        public async Task<IActionResult> ApprovePost(int id)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            var post = await _context.Posts.FindAsync(id);
            if (post == null)
            {
                return NotFound();
            }

            // Get author user ID
            var author = await _context.Users.FirstOrDefaultAsync(u => u.FullName == post.Author);
            var authorUserId = author?.UserId;

            post.Status = "Approved";
            post.IsPublished = true; // ✅ Auto-publish when approved
            post.ApprovedBy = userId.Value;
            post.ApprovedAt = DateTime.UtcNow;
            post.PublishedAt = DateTime.UtcNow;
            post.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // ✅ Send notification to post author
            if (authorUserId.HasValue)
            {
                Console.WriteLine(
                    $"🔔 [PostsController] Creating post approved notification for PostId={id}, AuthorUserId={authorUserId.Value}"
                );
                try
                {
                    await _notificationService.CreatePostApprovedNotificationAsync(
                        id,
                        authorUserId.Value
                    );
                    Console.WriteLine(
                        $"✅ [PostsController] Post approved notification created successfully"
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"❌ [PostsController] Error creating post approved notification: {ex.Message}"
                    );
                }
            }

            return NoContent();
        }

        // PUT: api/Posts/5/reject (Admin only)
        [Authorize(Roles = "Admin,SuperAdmin,Manager,Staff")]
        [HttpPut("{id}/reject")]
        public async Task<IActionResult> RejectPost(int id, [FromBody] RejectPostDto? dto = null)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            var post = await _context.Posts.FindAsync(id);
            if (post == null)
            {
                return NotFound();
            }

            // Get author user ID
            var author = await _context.Users.FirstOrDefaultAsync(u => u.FullName == post.Author);
            var authorUserId = author?.UserId;

            post.Status = "Rejected";
            post.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // ✅ Send notification to post author
            if (authorUserId.HasValue)
            {
                Console.WriteLine(
                    $"🔔 [PostsController] Creating post rejected notification for PostId={id}, AuthorUserId={authorUserId.Value}"
                );
                try
                {
                    await _notificationService.CreatePostRejectedNotificationAsync(
                        id,
                        authorUserId.Value,
                        dto?.Reason
                    );
                    Console.WriteLine(
                        $"✅ [PostsController] Post rejected notification created successfully"
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine(
                        $"❌ [PostsController] Error creating post rejected notification: {ex.Message}"
                    );
                }
            }

            return NoContent();
        }

        // GET: api/Posts/pending-count (Admin only)
        [Authorize(Roles = "Admin,SuperAdmin,Manager,Staff")]
        [HttpGet("pending-count")]
        public async Task<ActionResult<int>> GetPendingCount()
        {
            var count = await _context.Posts.CountAsync(p => p.Status == "Pending");
            return Ok(count);
        }
    }
}

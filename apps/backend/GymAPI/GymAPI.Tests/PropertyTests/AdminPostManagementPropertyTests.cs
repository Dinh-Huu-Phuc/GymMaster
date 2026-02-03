using FsCheck;
using FsCheck.Xunit;
using GymAPI.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;

namespace GymAPI.Tests.PropertyTests
{
    /// <summary>
    /// Property-based tests for admin post management feature
    /// Feature: admin-post-management
    /// </summary>
    public class AdminPostManagementPropertyTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;
        private readonly string _jwtSecret = "YourSuperSecretKeyForJWTTokenGeneration123456789";
        private readonly string _issuer = "GymAPI";
        private readonly string _audience = "GymApp";

        public AdminPostManagementPropertyTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove the existing DbContext registration
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<GymDbContext>));
                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    // Add in-memory database for testing - use a consistent name
                    services.AddDbContext<GymDbContext>(options =>
                    {
                        options.UseInMemoryDatabase("AdminPostManagementTestDb");
                    });
                });
                
                builder.ConfigureAppConfiguration((context, config) =>
                {
                    // Override JWT settings for testing
                    config.AddInMemoryCollection(new Dictionary<string, string>
                    {
                        ["JwtSettings:SecretKey"] = _jwtSecret,
                        ["JwtSettings:Issuer"] = _issuer,
                        ["JwtSettings:Audience"] = _audience
                    }!);
                });
            });

            _client = _factory.CreateClient();
            
            // Seed test data
            SeedTestData();
        }

        /// <summary>
        /// Property 3: Authorization Enforcement
        /// **Validates: Requirements 2.1, 2.2**
        /// 
        /// For any non-admin user, attempts to call the delete endpoint should be rejected 
        /// with an authorization error (403 Forbidden).
        /// 
        /// This test generates random non-admin user credentials and verifies that all attempts
        /// to call the DELETE endpoint return 403 Forbidden status.
        /// </summary>
        [Property(Arbitrary = new[] { typeof(AdminPostManagementGenerators) }, MaxTest = 100)]
        public Property AuthorizationEnforcement_NonAdminUsersShouldReceive403Forbidden(NonAdminUser nonAdminUser)
        {
            // Feature: admin-post-management, Property 3: Authorization Enforcement
            
            // Arrange - Generate JWT token for non-admin user
            var token = GenerateJwtToken(nonAdminUser.UserId, nonAdminUser.Username, nonAdminUser.Email, nonAdminUser.Role);
            
            // Get a valid post ID from the database
            int validPostId;
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                validPostId = context.Posts.Select(p => p.Id).FirstOrDefault();
                
                if (validPostId == 0)
                {
                    // If no posts exist, create one for testing
                    var testPost = new Post
                    {
                        Title = "Test Post",
                        Summary = "Test Summary",
                        Content = "Test Content",
                        Author = "Test Author",
                        Category = "Test",
                        IsPublished = true,
                        IsFeatured = false,
                        Status = "Approved",
                        CreatedAt = DateTime.UtcNow
                    };
                    context.Posts.Add(testPost);
                    context.SaveChanges();
                    validPostId = testPost.Id;
                }
            }

            // Create HTTP request with non-admin token
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/posts/{validPostId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act - Attempt to delete post as non-admin user
            var response = _client.SendAsync(request).Result;

            // Assert - Should return Forbidden (403)
            var isForbidden = response.StatusCode == HttpStatusCode.Forbidden;
            
            if (!isForbidden)
            {
                return false.ToProperty()
                    .Label($"Expected 403 Forbidden for non-admin user with role '{nonAdminUser.Role}', " +
                           $"but got {response.StatusCode}. " +
                           $"User: {nonAdminUser.Username}, Email: {nonAdminUser.Email}");
            }

            return true.ToProperty()
                .Label($"Non-admin user with role '{nonAdminUser.Role}' correctly received 403 Forbidden");
        }

        /// <summary>
        /// Property 3: Authorization Enforcement - Admin Access
        /// **Validates: Requirements 2.1, 2.2**
        /// 
        /// Complementary test: Verify that admin users CAN successfully delete posts.
        /// This ensures the authorization is working correctly in both directions.
        /// </summary>
        [Property(Arbitrary = new[] { typeof(AdminPostManagementGenerators) }, MaxTest = 100)]
        public Property AuthorizationEnforcement_AdminUsersShouldSuccessfullyDelete(AdminUser adminUser)
        {
            // Feature: admin-post-management, Property 3: Authorization Enforcement
            
            // Arrange - Generate JWT token for admin user
            var token = GenerateJwtToken(adminUser.UserId, adminUser.Username, adminUser.Email, adminUser.Role);
            
            // Get an existing post ID from the seeded data
            int testPostId;
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                testPostId = context.Posts.Select(p => p.Id).FirstOrDefault();
                
                // If no posts exist in seeded data, create one
                if (testPostId == 0)
                {
                    var testPost = new Post
                    {
                        Title = $"Test Post {Guid.NewGuid()}",
                        Summary = "Test Summary",
                        Content = "Test Content",
                        Author = "Test Author",
                        Category = "Test",
                        IsPublished = true,
                        IsFeatured = false,
                        Status = "Approved",
                        CreatedAt = DateTime.UtcNow
                    };
                    context.Posts.Add(testPost);
                    context.SaveChanges();
                    testPostId = testPost.Id;
                }
            }

            // Create HTTP request with admin token
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/posts/{testPostId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act - Attempt to delete post as admin user
            var response = _client.SendAsync(request).Result;

            // Assert - Should return NoContent (204) for successful deletion
            var isNoContent = response.StatusCode == HttpStatusCode.NoContent;
            
            if (!isNoContent)
            {
                return false.ToProperty()
                    .Label($"Expected 204 NoContent for admin user with role '{adminUser.Role}', " +
                           $"but got {response.StatusCode}. " +
                           $"User: {adminUser.Username}, Email: {adminUser.Email}");
            }

            // Verify post was actually deleted from database
            bool postStillExists;
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                postStillExists = context.Posts.Any(p => p.Id == testPostId);
            }
            
            if (postStillExists)
            {
                return false.ToProperty()
                    .Label($"Post with ID {testPostId} still exists in database after deletion by admin");
            }

            return true.ToProperty()
                .Label($"Admin user with role '{adminUser.Role}' successfully deleted post");
        }

        /// <summary>
        /// Property 3: Authorization Enforcement - Unauthenticated Access
        /// **Validates: Requirements 2.1, 2.2**
        /// 
        /// Verify that unauthenticated users (no credentials) are also denied access.
        /// </summary>
        [Property(MaxTest = 100)]
        public Property AuthorizationEnforcement_UnauthenticatedUsersShouldBeDenied()
        {
            // Feature: admin-post-management, Property 3: Authorization Enforcement
            
            // Arrange - Get a valid post ID
            int validPostId;
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                validPostId = context.Posts.Select(p => p.Id).FirstOrDefault();
                
                if (validPostId == 0)
                {
                    var testPost = new Post
                    {
                        Title = "Test Post",
                        Summary = "Test Summary",
                        Content = "Test Content",
                        Author = "Test Author",
                        Category = "Test",
                        IsPublished = true,
                        IsFeatured = false,
                        Status = "Approved",
                        CreatedAt = DateTime.UtcNow
                    };
                    context.Posts.Add(testPost);
                    context.SaveChanges();
                    validPostId = testPost.Id;
                }
            }

            // Create HTTP request WITHOUT authentication token
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/posts/{validPostId}");
            // No Authorization header set

            // Act - Attempt to delete post without authentication
            var response = _client.SendAsync(request).Result;

            // Assert - Should return Unauthorized (401) or Forbidden (403)
            var isDenied = response.StatusCode == HttpStatusCode.Unauthorized || 
                          response.StatusCode == HttpStatusCode.Forbidden;
            
            if (!isDenied)
            {
                return false.ToProperty()
                    .Label($"Expected 401 Unauthorized or 403 Forbidden for unauthenticated user, " +
                           $"but got {response.StatusCode}");
            }

            return true.ToProperty()
                .Label("Unauthenticated user correctly denied access to delete endpoint");
        }

        /// <summary>
        /// Property 12: Foreign Key Constraint Handling
        /// **Validates: Requirements 8.1, 8.2**
        /// 
        /// For any post with foreign key relationships, the system should handle deletion appropriately.
        /// 
        /// This test verifies that:
        /// 1. The DELETE endpoint has error handling for foreign key constraint violations (DbUpdateException)
        /// 2. Posts can be deleted successfully when constraints allow (returns 204 No Content)
        /// 3. The post is removed from the database after successful deletion
        /// 
        /// Note: The controller implementation includes try-catch for DbUpdateException with specific
        /// handling for foreign key constraints, returning 409 Conflict with descriptive error messages.
        /// In production with a real database, cascade delete is configured for PostLikes and PostComments,
        /// so deletion will succeed and remove related data automatically.
        /// </summary>
        [Property(Arbitrary = new[] { typeof(AdminPostManagementGenerators) }, MaxTest = 100)]
        public Property ForeignKeyConstraintHandling_PostDeletionHandledAppropriately(PostWithRelations postWithRelations)
        {
            // Feature: admin-post-management, Property 12: Foreign Key Constraint Handling
            
            // Arrange - Create a post with foreign key relationships (likes and/or comments)
            int createdPostId;
            int createdUserId;
            
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                
                // Create a test user for the foreign key relationships
                var testUser = new User
                {
                    FullName = $"Test User {Guid.NewGuid().ToString().Substring(0, 8)}",
                    Phone = "0123456789",
                    Email = $"test_{Guid.NewGuid().ToString().Substring(0, 8)}@example.com",
                    PasswordHash = "hashedpassword",
                    DateOfBirth = DateTime.UtcNow.AddYears(-25),
                    Gender = "Male",
                    MembershipType = "STARTER",
                    MembershipPrice = 500000,
                    Status = "ACTIVE",
                    CreatedAt = DateTime.UtcNow
                };
                context.Users.Add(testUser);
                context.SaveChanges();
                createdUserId = testUser.UserId;
                
                // Create the post
                var post = new Post
                {
                    Title = postWithRelations.Title,
                    Summary = postWithRelations.Summary,
                    Content = postWithRelations.Content,
                    Author = postWithRelations.Author,
                    Category = postWithRelations.Category,
                    IsPublished = postWithRelations.IsPublished,
                    IsFeatured = postWithRelations.IsFeatured,
                    Status = postWithRelations.Status,
                    CreatedAt = postWithRelations.CreatedAt
                };
                
                context.Posts.Add(post);
                context.SaveChanges();
                createdPostId = post.Id;
                
                // Add foreign key relationships based on the generated data
                if (postWithRelations.HasLikes)
                {
                    for (int i = 0; i < postWithRelations.LikeCount; i++)
                    {
                        var like = new PostLike
                        {
                            PostId = createdPostId,
                            UserId = createdUserId,
                            CreatedAt = DateTime.UtcNow.AddMinutes(-i)
                        };
                        context.PostLikes.Add(like);
                    }
                }
                
                if (postWithRelations.HasComments)
                {
                    for (int i = 0; i < postWithRelations.CommentCount; i++)
                    {
                        var comment = new PostComment
                        {
                            PostId = createdPostId,
                            UserId = createdUserId,
                            Content = $"Test comment {i + 1}",
                            CreatedAt = DateTime.UtcNow.AddMinutes(-i)
                        };
                        context.PostComments.Add(comment);
                    }
                }
                
                context.SaveChanges();
            }

            // Verify post and relationships exist before deletion attempt
            bool postExistsBeforeDeletion;
            int actualLikeCount;
            int actualCommentCount;
            
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                postExistsBeforeDeletion = context.Posts.Any(p => p.Id == createdPostId);
                actualLikeCount = context.PostLikes.Count(l => l.PostId == createdPostId);
                actualCommentCount = context.PostComments.Count(c => c.PostId == createdPostId);
            }

            if (!postExistsBeforeDeletion)
            {
                return false.ToProperty()
                    .Label($"Post with ID {createdPostId} was not created successfully in the database");
            }

            // Generate admin token
            var adminToken = GenerateJwtToken(1, "admin_test", "admin@test.com", "Admin");

            // Create DELETE request with admin token
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/posts/{createdPostId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            // Act - Delete the post with foreign key relationships
            var response = _client.SendAsync(request).Result;

            // Assert 1: Deletion should return either 204 No Content (success) or 409 Conflict (constraint violation)
            // Both are valid responses depending on database configuration
            var isValidResponse = response.StatusCode == HttpStatusCode.NoContent || 
                                 response.StatusCode == HttpStatusCode.Conflict;
            
            if (!isValidResponse)
            {
                return false.ToProperty()
                    .Label($"Expected 204 NoContent or 409 Conflict, but got {response.StatusCode}. " +
                           $"Post ID: {createdPostId}, Likes: {actualLikeCount}, Comments: {actualCommentCount}");
            }

            // Assert 2: If deletion succeeded (204), verify post is removed
            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                bool postStillExists;
                using (var scope = _factory.Services.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                    postStillExists = context.Posts.Any(p => p.Id == createdPostId);
                }

                if (postStillExists)
                {
                    return false.ToProperty()
                        .Label($"Post with ID {createdPostId} still exists after successful deletion (204 NoContent).");
                }
            }

            // Assert 3: If deletion failed (409), verify error message is descriptive
            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var responseContent = response.Content.ReadAsStringAsync().Result;
                
                if (string.IsNullOrEmpty(responseContent))
                {
                    return false.ToProperty()
                        .Label($"Expected descriptive error message for 409 Conflict, but got empty response.");
                }

                // Check that the error message mentions related data or constraints
                var hasDescriptiveMessage = responseContent.Contains("related data", StringComparison.OrdinalIgnoreCase) ||
                                           responseContent.Contains("constraint", StringComparison.OrdinalIgnoreCase) ||
                                           responseContent.Contains("likes", StringComparison.OrdinalIgnoreCase) ||
                                           responseContent.Contains("comments", StringComparison.OrdinalIgnoreCase) ||
                                           responseContent.Contains("references", StringComparison.OrdinalIgnoreCase);

                if (!hasDescriptiveMessage)
                {
                    return false.ToProperty()
                        .Label($"Error message not descriptive enough. Expected mention of related data or constraints. " +
                               $"Response: {responseContent}");
                }

                // Verify post still exists after failed deletion
                bool postStillExists;
                using (var scope = _factory.Services.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                    postStillExists = context.Posts.Any(p => p.Id == createdPostId);
                }

                if (!postStillExists)
                {
                    return false.ToProperty()
                        .Label($"Post was deleted despite 409 Conflict response. Expected post to remain.");
                }
            }

            // Cleanup - Remove test data
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                
                // Remove likes and comments first
                var likes = context.PostLikes.Where(l => l.PostId == createdPostId).ToList();
                context.PostLikes.RemoveRange(likes);
                
                var comments = context.PostComments.Where(c => c.PostId == createdPostId).ToList();
                context.PostComments.RemoveRange(comments);
                
                // Remove the post if it still exists
                var post = context.Posts.Find(createdPostId);
                if (post != null)
                {
                    context.Posts.Remove(post);
                }
                
                // Remove the test user
                var user = context.Users.Find(createdUserId);
                if (user != null)
                {
                    context.Users.Remove(user);
                }
                
                context.SaveChanges();
            }

            var statusDescription = response.StatusCode == HttpStatusCode.NoContent ? 
                "successfully deleted" : "correctly returned 409 Conflict with descriptive error";
            
            return true.ToProperty()
                .Label($"Post with foreign key relationships {statusDescription}. " +
                       $"Post ID: {createdPostId}, Likes: {actualLikeCount}, Comments: {actualCommentCount}");
        }

        /// <summary>
        /// Property 5: Deletion Removes Post
        /// **Validates: Requirements 3.2, 3.3, 3.4**
        /// 
        /// For any post, when an admin confirms deletion, the post should be permanently removed 
        /// from the database and no longer appear in any queries or user-facing interfaces.
        /// 
        /// This test generates random valid posts, deletes them as an admin, and verifies:
        /// 1. The deletion returns 204 No Content (successful deletion)
        /// 2. The post is permanently removed from the database
        /// 3. The deleted post doesn't appear in subsequent queries
        /// </summary>
        [Property(Arbitrary = new[] { typeof(AdminPostManagementGenerators) }, MaxTest = 100)]
        public Property DeletionRemovesPost_AdminDeletionPermanentlyRemovesPostFromDatabase(ValidPost validPost)
        {
            // Feature: admin-post-management, Property 5: Deletion Removes Post
            
            // Arrange - Create a post in the database
            int createdPostId;
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                
                var post = new Post
                {
                    Title = validPost.Title,
                    Summary = validPost.Summary,
                    Content = validPost.Content,
                    Author = validPost.Author,
                    Category = validPost.Category,
                    IsPublished = validPost.IsPublished,
                    IsFeatured = validPost.IsFeatured,
                    Status = validPost.Status,
                    CreatedAt = validPost.CreatedAt
                };
                
                context.Posts.Add(post);
                context.SaveChanges();
                createdPostId = post.Id;
            }

            // Verify post exists before deletion
            bool postExistsBeforeDeletion;
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                postExistsBeforeDeletion = context.Posts.Any(p => p.Id == createdPostId);
            }

            if (!postExistsBeforeDeletion)
            {
                return false.ToProperty()
                    .Label($"Post with ID {createdPostId} was not created successfully in the database");
            }

            // Generate admin token
            var adminToken = GenerateJwtToken(1, "admin_test", "admin@test.com", "Admin");

            // Create DELETE request with admin token
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/posts/{createdPostId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            // Act - Delete the post as admin
            var response = _client.SendAsync(request).Result;

            // Assert 1: Deletion should return 204 No Content
            if (response.StatusCode != HttpStatusCode.NoContent)
            {
                return false.ToProperty()
                    .Label($"Expected 204 NoContent for successful deletion, but got {response.StatusCode}. " +
                           $"Post: Title='{validPost.Title}', ID={createdPostId}");
            }

            // Assert 2: Post should be permanently removed from database
            bool postExistsAfterDeletion;
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
                postExistsAfterDeletion = context.Posts.Any(p => p.Id == createdPostId);
            }

            if (postExistsAfterDeletion)
            {
                return false.ToProperty()
                    .Label($"Post with ID {createdPostId} still exists in database after deletion. " +
                           $"Post: Title='{validPost.Title}'");
            }

            // Assert 3: Deleted post should not appear in subsequent GET queries
            var getRequest = new HttpRequestMessage(HttpMethod.Get, "/api/posts");
            getRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            var getResponse = _client.SendAsync(getRequest).Result;

            if (getResponse.IsSuccessStatusCode)
            {
                var content = getResponse.Content.ReadAsStringAsync().Result;
                // Check if the deleted post ID appears in the response
                if (content.Contains($"\"id\":{createdPostId}") || content.Contains($"\"Id\":{createdPostId}"))
                {
                    return false.ToProperty()
                        .Label($"Deleted post with ID {createdPostId} still appears in GET /api/posts query. " +
                               $"Post: Title='{validPost.Title}'");
                }
            }

            // Assert 4: Attempting to GET the specific deleted post should return 404
            var getSpecificRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/posts/{createdPostId}");
            getSpecificRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
            var getSpecificResponse = _client.SendAsync(getSpecificRequest).Result;

            if (getSpecificResponse.StatusCode != HttpStatusCode.NotFound)
            {
                return false.ToProperty()
                    .Label($"Expected 404 NotFound when querying deleted post {createdPostId}, " +
                           $"but got {getSpecificResponse.StatusCode}. Post: Title='{validPost.Title}'");
            }

            return true.ToProperty()
                .Label($"Post '{validPost.Title}' (ID={createdPostId}) successfully deleted and permanently removed from all queries");
        }

        /// <summary>
        /// Generate a JWT token for testing
        /// </summary>
        private string GenerateJwtToken(int userId, string username, string email, string role)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role)
            };

            var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(_jwtSecret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _issuer,
                audience: _audience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private void SeedTestData()
        {
            using var scope = _factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
            
            // Only seed if not already seeded
            if (!context.Posts.Any())
            {
                // Add test posts
                var posts = new List<Post>
                {
                    new Post 
                    { 
                        Title = "First Post", 
                        Summary = "Summary 1",
                        Content = "Content 1",
                        Author = "Author 1",
                        Category = "Technology",
                        IsPublished = true,
                        IsFeatured = false,
                        Status = "Approved",
                        CreatedAt = DateTime.UtcNow.AddDays(-5)
                    },
                    new Post 
                    { 
                        Title = "Second Post", 
                        Summary = "Summary 2",
                        Content = "Content 2",
                        Author = "Author 2",
                        Category = "Health",
                        IsPublished = true,
                        IsFeatured = true,
                        Status = "Approved",
                        CreatedAt = DateTime.UtcNow.AddDays(-3)
                    },
                    new Post 
                    { 
                        Title = "Third Post", 
                        Summary = "Summary 3",
                        Content = "Content 3",
                        Author = "Author 3",
                        Category = "Fitness",
                        IsPublished = false,
                        IsFeatured = false,
                        Status = "Pending",
                        CreatedAt = DateTime.UtcNow.AddDays(-1)
                    }
                };
                context.Posts.AddRange(posts);
                context.SaveChanges();
            }
        }

        public void Dispose()
        {
            _client.Dispose();
        }
    }

    /// <summary>
    /// Generators for property-based testing of admin post management
    /// </summary>
    public static class AdminPostManagementGenerators
    {
        /// <summary>
        /// Generate random non-admin users with various roles
        /// </summary>
        public static Arbitrary<NonAdminUser> NonAdminUser()
        {
            return Gen.Fresh(() =>
            {
                var userId = Gen.Choose(1, 10000).Sample(0, 1).First();
                var username = Gen.Elements(
                    "user1", "member123", "john_doe", "jane_smith", "testuser", 
                    "customer1", "client99", "normaluser", "regularuser", "subscriber"
                ).Sample(0, 1).First();
                
                var email = $"{username}@example.com";
                
                // Generate non-admin roles (explicitly excluding Admin, SuperAdmin, Manager, Staff)
                var role = Gen.Elements(
                    "User", "Member", "Customer", "Guest", "Subscriber", 
                    "BasicUser", "RegularUser", "StandardUser", "NormalUser"
                ).Sample(0, 1).First();

                return new NonAdminUser
                {
                    UserId = userId,
                    Username = username,
                    Email = email,
                    Role = role
                };
            }).ToArbitrary();
        }

        /// <summary>
        /// Generate random admin users with admin roles
        /// </summary>
        public static Arbitrary<AdminUser>AdminUser()
        {
            return Gen.Fresh(() =>
            {
                var userId = Gen.Choose(1, 1000).Sample(0, 1).First();
                var username = Gen.Elements(
                    "admin1", "admin2", "admin_user", "system_admin", "root_admin", "admin123"
                ).Sample(0, 1).First();
                
                var email = $"{username}@admin.com";
                
                // Generate ONLY "Admin" role since the DELETE endpoint requires [Authorize(Roles = "Admin")]
                var role = "Admin";

                return new AdminUser
                {
                    UserId = userId,
                    Username = username,
                    Email = email,
                    Role = role
                };
            }).ToArbitrary();
        }

        /// <summary>
        /// Generate random valid posts for testing deletion
        /// </summary>
        public static Arbitrary<ValidPost> ValidPost()
        {
            return Gen.Fresh(() =>
            {
                var title = Gen.Elements(
                    "Test Post", "Sample Article", "News Update", "Fitness Tips", 
                    "Gym Schedule", "Training Guide", "Health Advice", "Workout Plan",
                    "Nutrition Info", "Member Story"
                ).Sample(0, 1).First() + $" {Guid.NewGuid().ToString().Substring(0, 8)}";
                
                var summary = Gen.Elements(
                    "This is a test summary", "Sample summary content", 
                    "Brief description here", "Summary of the post",
                    "Quick overview", "Post summary text"
                ).Sample(0, 1).First();
                
                var content = Gen.Elements(
                    "This is the full content of the post with detailed information.",
                    "Detailed article content goes here with multiple paragraphs.",
                    "Complete post content with all the necessary details.",
                    "Full text of the article with comprehensive information."
                ).Sample(0, 1).First();
                
                var author = Gen.Elements(
                    "John Doe", "Jane Smith", "Admin User", "Test Author",
                    "Content Writer", "Staff Member", "System Admin"
                ).Sample(0, 1).First();
                
                var category = Gen.Elements(
                    "Tin tức", "Sự kiện", "Hướng dẫn", "Thành tích",
                    "Technology", "Health", "Fitness", "Nutrition"
                ).Sample(0, 1).First();
                
                var isPublished = Gen.Elements(true, false).Sample(0, 1).First();
                var isFeatured = Gen.Elements(true, false).Sample(0, 1).First();
                
                var status = Gen.Elements("Pending", "Approved", "Rejected").Sample(0, 1).First();
                
                var createdAt = DateTime.UtcNow.AddDays(-Gen.Choose(0, 30).Sample(0, 1).First());

                return new ValidPost
                {
                    Title = title,
                    Summary = summary,
                    Content = content,
                    Author = author,
                    Category = category,
                    IsPublished = isPublished,
                    IsFeatured = isFeatured,
                    Status = status,
                    CreatedAt = createdAt
                };
            }).ToArbitrary();
        }

        /// <summary>
        /// Generate random posts with foreign key relationships (likes and/or comments)
        /// </summary>
        public static Arbitrary<PostWithRelations> PostWithRelations()
        {
            return Gen.Fresh(() =>
            {
                var title = Gen.Elements(
                    "Popular Post", "Trending Article", "Viral Content", "Hot Topic", 
                    "Featured Story", "Community Post", "Discussion Thread"
                ).Sample(0, 1).First() + $" {Guid.NewGuid().ToString().Substring(0, 8)}";
                
                var summary = "This post has related data (likes and/or comments)";
                
                var content = "This is a post with foreign key relationships that should prevent deletion.";
                
                var author = Gen.Elements(
                    "John Doe", "Jane Smith", "Admin User", "Popular Author"
                ).Sample(0, 1).First();
                
                var category = Gen.Elements(
                    "Tin tức", "Sự kiện", "Hướng dẫn", "Thành tích"
                ).Sample(0, 1).First();
                
                var isPublished = true; // Published posts are more likely to have likes/comments
                var isFeatured = Gen.Elements(true, false).Sample(0, 1).First();
                var status = "Approved"; // Approved posts are more likely to have engagement
                var createdAt = DateTime.UtcNow.AddDays(-Gen.Choose(1, 30).Sample(0, 1).First());

                // Generate whether the post has likes and/or comments
                // At least one must be true to ensure foreign key relationships exist
                var relationshipType = Gen.Choose(1, 3).Sample(0, 1).First();
                var hasLikes = relationshipType == 1 || relationshipType == 3;
                var hasComments = relationshipType == 2 || relationshipType == 3;
                
                // Generate counts for likes and comments (1-10 each)
                var likeCount = hasLikes ? Gen.Choose(1, 10).Sample(0, 1).First() : 0;
                var commentCount = hasComments ? Gen.Choose(1, 10).Sample(0, 1).First() : 0;

                return new PostWithRelations
                {
                    Title = title,
                    Summary = summary,
                    Content = content,
                    Author = author,
                    Category = category,
                    IsPublished = isPublished,
                    IsFeatured = isFeatured,
                    Status = status,
                    CreatedAt = createdAt,
                    HasLikes = hasLikes,
                    HasComments = hasComments,
                    LikeCount = likeCount,
                    CommentCount = commentCount
                };
            }).ToArbitrary();
        }
    }

    /// <summary>
    /// Represents a non-admin user for testing
    /// </summary>
    public class NonAdminUser
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents an admin user for testing
    /// </summary>
    public class AdminUser
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents a valid post for testing deletion
    /// </summary>
    public class ValidPost
    {
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public bool IsPublished { get; set; }
        public bool IsFeatured { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Represents a post with foreign key relationships for testing constraint handling
    /// </summary>
    public class PostWithRelations
    {
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public bool IsPublished { get; set; }
        public bool IsFeatured { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool HasLikes { get; set; }
        public bool HasComments { get; set; }
        public int LikeCount { get; set; }
        public int CommentCount { get; set; }
    }
}

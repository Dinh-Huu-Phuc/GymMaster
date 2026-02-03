using Microsoft.EntityFrameworkCore;
using GymAPI.Models;

namespace GymAPI.Data
{
    public class GymDbContext : DbContext
    {
        public GymDbContext(DbContextOptions<GymDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }
        
        // Ecommerce entities
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Discount> Discounts { get; set; }
        public DbSet<ProductVariant> ProductVariants { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Trainer> Trainers { get; set; }
        public DbSet<PTBooking> PTBookings { get; set; }
        public DbSet<PTAvailability> PTAvailabilities { get; set; }
        public DbSet<PTRating> PTRatings { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<PostLike> PostLikes { get; set; }
        public DbSet<PostComment> PostComments { get; set; }
        

        
        // Membership entities
        public DbSet<MembershipPlan> MembershipPlans { get; set; }
        public DbSet<MembershipPurchase> MembershipPurchases { get; set; }
        public DbSet<MembershipDiscount> MembershipDiscounts { get; set; }
        
        // Chat entities
        public DbSet<ChatMessage> ChatMessages { get; set; }
        
        // Notification entities
        public DbSet<Notification> Notifications { get; set; }
        
        // Staff entities
        public DbSet<Staff> Staff { get; set; }
        
        // Commission entities
        public DbSet<Commission> Commissions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.UserId);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.HasIndex(e => e.MembershipId).IsUnique();
                entity.Property(e => e.MembershipPrice).HasPrecision(10, 2);
            });

            // Admin configuration
            modelBuilder.Entity<Admin>(entity =>
            {
                entity.HasKey(e => e.AdminId);
                entity.HasIndex(e => e.Email).IsUnique();
            });

            // PasswordResetToken configuration
            modelBuilder.Entity<PasswordResetToken>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasOne(e => e.User)
                      .WithMany(u => u.PasswordResetTokens)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Ecommerce entity configurations
            ConfigureEcommerceEntities(modelBuilder);
            
            // PT Booking configurations
            ConfigurePTBookingEntities(modelBuilder);
            
            // Post configurations
            ConfigurePostEntities(modelBuilder);
            
            // Chat configurations
            ConfigureChatEntities(modelBuilder);
            
            // Notification configurations
            ConfigureNotificationEntities(modelBuilder);
            
            // Commission configurations
            ConfigureCommissionEntities(modelBuilder);
            
            // Membership configurations
            ConfigureMembershipEntities(modelBuilder);
        }

        private void ConfigurePostEntities(ModelBuilder modelBuilder)
        {
            // PostLike configuration
            modelBuilder.Entity<PostLike>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.HasOne(e => e.Post)
                      .WithMany(p => p.Likes)
                      .HasForeignKey(e => e.PostId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasIndex(e => e.PostId);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => new { e.PostId, e.UserId }).IsUnique();
            });

            // PostComment configuration
            modelBuilder.Entity<PostComment>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.HasOne(e => e.Post)
                      .WithMany(p => p.Comments)
                      .HasForeignKey(e => e.PostId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasIndex(e => e.PostId);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.CreatedAt);
            });
        }

        private void ConfigurePTBookingEntities(ModelBuilder modelBuilder)
        {
            // Trainer configuration
            modelBuilder.Entity<Trainer>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Rating).HasPrecision(3, 2).HasDefaultValue(5.0m);
                entity.Property(e => e.AverageRating).HasPrecision(3, 2).HasDefaultValue(0.0m);
                entity.HasIndex(e => e.IsAvailable);
                entity.HasCheckConstraint("CK_Trainer_AverageRating", "AverageRating >= 0 AND AverageRating <= 5");
                entity.HasCheckConstraint("CK_Trainer_TotalRatings", "TotalRatings >= 0");
            });

            // PTBooking configuration
            modelBuilder.Entity<PTBooking>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.Trainer)
                      .WithMany(t => t.Bookings)
                      .HasForeignKey(e => e.TrainerId)
                      .OnDelete(DeleteBehavior.Restrict);
                
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.TrainerId);
                entity.HasIndex(e => e.BookingDate);
                entity.HasIndex(e => e.Status);
            });

            // PTRating configuration
            modelBuilder.Entity<PTRating>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.HasOne(e => e.Booking)
                      .WithOne(b => b.Rating)
                      .HasForeignKey<PTRating>(e => e.BookingId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.NoAction);
                
                entity.HasOne(e => e.Trainer)
                      .WithMany(t => t.Ratings)
                      .HasForeignKey(e => e.TrainerId)
                      .OnDelete(DeleteBehavior.NoAction);
                
                entity.HasIndex(e => e.BookingId).IsUnique();
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.TrainerId);
                entity.HasIndex(e => e.CreatedAt);
                
                entity.HasCheckConstraint("CK_PTRating_Rating", "Rating >= 1 AND Rating <= 5");
            });
        }

        private void ConfigureEcommerceEntities(ModelBuilder modelBuilder)
        {
            // Category configuration
            modelBuilder.Entity<Category>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Slug).IsRequired().HasMaxLength(100);
                entity.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);
                
                // Indexes for performance
                entity.HasIndex(e => e.Slug).IsUnique();
                entity.HasIndex(e => e.IsActive);
                entity.HasIndex(e => e.Name);
            });

            // Product configuration
            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(500);
                entity.Property(e => e.Content).HasMaxLength(2000);
                entity.Property(e => e.BasePrice).HasPrecision(10, 2).IsRequired();
                entity.Property(e => e.AverageRating).HasPrecision(3, 2).HasDefaultValue(0);
                entity.Property(e => e.ImageUrl).HasMaxLength(500);
                
                // Foreign key configuration
                entity.HasOne(e => e.Category)
                      .WithMany(c => c.Products)
                      .HasForeignKey(e => e.CategoryId)
                      .OnDelete(DeleteBehavior.Restrict);
                
                // Indexes for performance
                entity.HasIndex(e => e.CategoryId);
                entity.HasIndex(e => e.Name);
                entity.HasIndex(e => e.BasePrice);
                entity.HasIndex(e => e.AverageRating);
                
                // Constraints
                entity.HasCheckConstraint("CK_Product_BasePrice", "BasePrice >= 0");
                entity.HasCheckConstraint("CK_Product_AverageRating", "AverageRating >= 0 AND AverageRating <= 5");
            });

            // Discount configuration
            modelBuilder.Entity<Discount>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.DiscountPercent).IsRequired();
                entity.Property(e => e.StartDate).IsRequired();
                entity.Property(e => e.EndDate).IsRequired();
                
                // Indexes for performance (discount queries often filter by date)
                entity.HasIndex(e => e.StartDate);
                entity.HasIndex(e => e.EndDate);
                entity.HasIndex(e => new { e.StartDate, e.EndDate });
                
                // Constraints
                entity.HasCheckConstraint("CK_Discount_Percent", "DiscountPercent >= 0 AND DiscountPercent <= 1");
                entity.HasCheckConstraint("CK_Discount_DateRange", "StartDate <= EndDate");
            });

            // ProductVariant configuration
            modelBuilder.Entity<ProductVariant>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Size).HasMaxLength(50);
                entity.Property(e => e.Color).HasMaxLength(50);
                entity.Property(e => e.PriceModifier).HasPrecision(10, 2).HasDefaultValue(0);
                entity.Property(e => e.StockQuantity).IsRequired().HasDefaultValue(0);
                
                // Foreign key configuration
                entity.HasOne(e => e.Product)
                      .WithMany(p => p.Variants)
                      .HasForeignKey(e => e.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                // Indexes for performance
                entity.HasIndex(e => e.ProductId);
                entity.HasIndex(e => e.Size);
                entity.HasIndex(e => e.Color);
                entity.HasIndex(e => e.StockQuantity);
                
                // Unique constraint for product-size-color combination
                entity.HasIndex(e => new { e.ProductId, e.Size, e.Color }).IsUnique();
                
                // Constraints
                entity.HasCheckConstraint("CK_ProductVariant_StockQuantity", "StockQuantity >= 0");
            });

            // Review configuration
            modelBuilder.Entity<Review>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.UserId).IsRequired();
                entity.Property(e => e.Rating).IsRequired();
                entity.Property(e => e.Comment).HasMaxLength(1000);
                
                // Foreign key configuration
                entity.HasOne(e => e.Product)
                      .WithMany(p => p.Reviews)
                      .HasForeignKey(e => e.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                // Indexes for performance
                entity.HasIndex(e => e.ProductId);
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.Rating);
                
                // Unique constraint to prevent duplicate reviews from same user for same product
                entity.HasIndex(e => new { e.UserId, e.ProductId }).IsUnique();
                
                // Constraints
                entity.HasCheckConstraint("CK_Review_Rating", "Rating >= 1 AND Rating <= 5");
            });

            // Configure Many-to-Many relationship between Product and Discount
            modelBuilder.Entity<Product>()
                .HasMany(p => p.Discounts)
                .WithMany(d => d.Products)
                .UsingEntity<Dictionary<string, object>>(
                    "ProductDiscounts",
                    j => j.HasOne<Discount>().WithMany().HasForeignKey("DiscountId").OnDelete(DeleteBehavior.Cascade),
                    j => j.HasOne<Product>().WithMany().HasForeignKey("ProductId").OnDelete(DeleteBehavior.Cascade),
                    j =>
                    {
                        j.HasKey("ProductId", "DiscountId");
                        j.HasIndex("ProductId");
                        j.HasIndex("DiscountId");
                        j.ToTable("ProductDiscounts");
                    });

            // Cart configuration
            modelBuilder.Entity<Cart>(entity =>
            {
                entity.HasKey(e => e.CartId);
                
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasIndex(e => e.UserId).IsUnique();
            });

            // CartItem configuration
            modelBuilder.Entity<CartItem>(entity =>
            {
                entity.HasKey(e => e.CartItemId);
                
                entity.HasOne(e => e.Cart)
                      .WithMany(c => c.CartItems)
                      .HasForeignKey(e => e.CartId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.Product)
                      .WithMany()
                      .HasForeignKey(e => e.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);
                
                entity.HasIndex(e => e.CartId);
                entity.HasIndex(e => e.ProductId);
                entity.HasIndex(e => new { e.CartId, e.ProductId }).IsUnique();
                
                entity.HasCheckConstraint("CK_CartItem_Quantity", "Quantity > 0");
            });
        }

        private void ConfigureMembershipEntities(ModelBuilder modelBuilder)
        {
            // MembershipPlan configuration
            modelBuilder.Entity<MembershipPlan>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Price).HasPrecision(10, 2).IsRequired();
                entity.HasIndex(e => e.Name);
                entity.HasIndex(e => e.IsActive);
                entity.HasCheckConstraint("CK_MembershipPlan_Price", "Price >= 0");
                entity.HasCheckConstraint("CK_MembershipPlan_Duration", "DurationDays > 0");
            });

            // MembershipPurchase configuration
            modelBuilder.Entity<MembershipPurchase>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasOne(e => e.MembershipPlan)
                      .WithMany()
                      .HasForeignKey(e => e.MembershipPlanId)
                      .OnDelete(DeleteBehavior.Restrict);
                
                entity.Property(e => e.PaidAmount).HasPrecision(10, 2).IsRequired();
                
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.MembershipPlanId);
                entity.HasIndex(e => e.PurchaseDate);
                entity.HasIndex(e => e.Status);
                
                entity.HasCheckConstraint("CK_MembershipPurchase_Amount", "PaidAmount >= 0");
            });
        }

        private void ConfigureChatEntities(ModelBuilder modelBuilder)
        {
            // ChatMessage configuration
            modelBuilder.Entity<ChatMessage>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.SessionId).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Message).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.Response).IsRequired().HasMaxLength(4000);
                
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.SetNull);
                
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.SessionId);
                entity.HasIndex(e => e.CreatedAt);
            });
        }
        
        private void ConfigureNotificationEntities(ModelBuilder modelBuilder)
        {
            // Notification configuration
            modelBuilder.Entity<Notification>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Message).IsRequired().HasMaxLength(1000);
                entity.Property(e => e.Type).IsRequired().HasMaxLength(50);
                entity.Property(e => e.IsRead).IsRequired().HasDefaultValue(false);
                
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                
                entity.HasIndex(e => e.UserId);
                entity.HasIndex(e => e.IsRead);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => new { e.UserId, e.IsRead });
            });
        }
        
        private void ConfigureCommissionEntities(ModelBuilder modelBuilder)
        {
            // Commission configuration
            modelBuilder.Entity<Commission>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                // Property configurations
                entity.Property(e => e.SessionPrice)
                      .HasPrecision(18, 2)
                      .IsRequired();
                
                entity.Property(e => e.GymRevenue)
                      .HasPrecision(18, 2)
                      .IsRequired();
                
                entity.Property(e => e.PTCommission)
                      .HasPrecision(18, 2)
                      .IsRequired();
                
                entity.Property(e => e.CompletedAt).IsRequired();
                entity.Property(e => e.CompletedBy).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();
                
                // Foreign key relationships
                entity.HasOne(e => e.Booking)
                      .WithMany()
                      .HasForeignKey(e => e.BookingId)
                      .OnDelete(DeleteBehavior.Restrict);
                
                entity.HasOne(e => e.CompletedByUser)
                      .WithMany()
                      .HasForeignKey(e => e.CompletedBy)
                      .OnDelete(DeleteBehavior.Restrict);
                
                // Indexes for performance
                entity.HasIndex(e => e.BookingId).IsUnique();
                entity.HasIndex(e => e.TrainerId);
                entity.HasIndex(e => e.CompletedAt);
                
                // Check constraints
                entity.HasCheckConstraint("CK_Commission_SessionPrice", "SessionPrice > 0");
                entity.HasCheckConstraint("CK_Commission_GymRevenue", "GymRevenue >= 0");
                entity.HasCheckConstraint("CK_Commission_PTCommission", "PTCommission >= 0");
            });
        }
    }
}
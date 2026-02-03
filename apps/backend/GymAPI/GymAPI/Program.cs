using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.StaticFiles;
using GymAPI.Data;
using GymAPI.Repositories;
using GymAPI.Services;
using GymAPI.Middleware;
using GymAPI.Hubs;
using DotNetEnv;

// Load .env file
Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Add Entity Framework
builder.Services.AddDbContext<GymDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

// Add ecommerce repositories
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IDiscountRepository, DiscountRepository>();
builder.Services.AddScoped<IProductVariantRepository, ProductVariantRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<ICartRepository, CartRepository>();

// Add services
builder.Services.AddScoped<IAuthService, AuthService>();

// Add ecommerce services
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IFilterService, FilterService>();
builder.Services.AddScoped<ISortService, SortService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();

// Add chat service
builder.Services.AddScoped<IChatService, ChatService>();

// Add notification service
builder.Services.AddScoped<INotificationService, NotificationService>();

// Add SignalR
builder.Services.AddSignalR();

// Add staff service
builder.Services.AddScoped<IStaffService, StaffService>();

// Add commission service
builder.Services.AddScoped<ICommissionService, CommissionService>();

// Add rating service
builder.Services.AddScoped<IRatingService, RatingService>();

// Add HttpClient for PaymentService
builder.Services.AddHttpClient<IPaymentService, PaymentService>();

// Add HttpClient for ChatService
builder.Services.AddHttpClient<IChatService, ChatService>();

// Add AutoMapper
builder.Services.AddAutoMapper(typeof(Program));

// Add JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey!))
    };
    
    // Configure JWT for SignalR
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/notificationHub"))
            {
                context.Token = accessToken;
            }
            
            return Task.CompletedTask;
        }
    };
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy
            .SetIsOriginAllowed(origin => true) // Allow any origin in development
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders("Content-Disposition");
    });
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.

// --- SỬA Ở ĐÂY: Luôn bật Swagger bất kể môi trường ---
app.UseSwagger();
app.UseSwaggerUI();
// -----------------------------------------------------

if (app.Environment.IsDevelopment())
{
    // Các cấu hình riêng cho Dev (nếu có)
}

// Add global exception handling middleware
app.UseMiddleware<GlobalExceptionMiddleware>();

// Disable HTTPS redirect in development
// app.UseHttpsRedirection();

// CORS must be FIRST - before static files
app.UseCors("AllowAngularApp");

app.UseAuthentication();
app.UseAuthorization();

// Enable static files serving from wwwroot - MUST be after auth but before MapControllers
app.UseStaticFiles();

// Serve uploaded files from wwwroot/uploads with custom path
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(builder.Environment.WebRootPath, "uploads")),
    RequestPath = "/uploads",
    OnPrepareResponse = ctx =>
    {
        // Log static file requests
        Console.WriteLine($"📁 Serving uploaded file: {ctx.Context.Request.Path}");
        
        // Add CORS headers for static files
        ctx.Context.Response.Headers.Append("Access-Control-Allow-Origin", "*");
        ctx.Context.Response.Headers.Append("Access-Control-Allow-Methods", "GET, OPTIONS");
        ctx.Context.Response.Headers.Append("Access-Control-Allow-Headers", "*");

        // Cache for 1 hour
        ctx.Context.Response.Headers.Append("Cache-Control", "public,max-age=3600");
    }
});

app.MapControllers();

// Map SignalR Hub
app.MapHub<NotificationHub>("/notificationHub");

// Map OPTIONS requests for API routes only (not static files)
app.MapMethods("/api/{**route}", new[] { "OPTIONS" }, () => Results.Ok());

// Seed the database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
    await DatabaseSeeder.SeedAsync(context);
}

app.Run();

// Make Program class accessible for testing
public partial class Program { }
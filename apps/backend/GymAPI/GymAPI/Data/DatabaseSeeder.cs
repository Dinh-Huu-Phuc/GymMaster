using GymAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Data
{
    public static class DatabaseSeeder
    {
        public static async Task SeedAsync(GymDbContext context)
        {
            // Ensure database is created
            await context.Database.EnsureCreatedAsync();

            // Check if categories already exist
            if (await context.Categories.AnyAsync())
            {
                // Categories exist, but check if trainers, staff, posts and membership plans need seeding
                await SeedTrainersAsync(context);
                await SeedStaffAsync(context);
                await SeedPostsAsync(context);
                await SeedMembershipPlansAsync(context);
                return; // Database has been seeded
            }

            // Seed only basic categories - no sample products
            var categories = new List<Category>
            {
                new Category { Name = "Tất cả", Slug = "all", IsActive = true },
                new Category { Name = "Thực Phẩm Bổ Sung", Slug = "supplements", IsActive = true },
                new Category { Name = "Thiết Bị", Slug = "equipment", IsActive = true },
                new Category { Name = "Trang Phục", Slug = "apparel", IsActive = true },
                new Category { Name = "Phụ Kiện", Slug = "accessories", IsActive = true }
            };

            context.Categories.AddRange(categories);
            await context.SaveChangesAsync();

            // Seed trainers
            await SeedTrainersAsync(context);

            // Seed staff accounts
            await SeedStaffAsync(context);

            // Seed posts
            await SeedPostsAsync(context);
            
            // Seed membership plans
            await SeedMembershipPlansAsync(context);

            // No sample products - admin will manage all products
        }

        private static async Task SeedTrainersAsync(GymDbContext context)
        {
            // Check if trainers already exist
            if (await context.Trainers.AnyAsync())
            {
                return; // Trainers already seeded
            }

            var trainers = new List<Trainer>
            {
                new Trainer
                {
                    Name = "Nguyễn Văn Minh",
                    Specialization = "Tăng cơ & Sức mạnh",
                    Bio = "10 năm kinh nghiệm huấn luyện bodybuilding, từng thi đấu quốc gia",
                    YearsOfExperience = 10,
                    Rating = 4.9m,
                    IsAvailable = true,
                    Gender = "Nam",
                    ExpertiseArea = "Bodybuilding, Powerlifting, Tăng cơ",
                    Expertise = "Tăng cơ, Giảm mỡ, Tạo dáng thể hình",
                    TrainingStyle = "Tập nặng, Tập tập trung, Progressive Overload",
                    Certifications = "ISSA Certified Personal Trainer, ACE Fitness Nutrition Specialist",
                    Achievements = "Vô địch Bodybuilding Quốc gia 2020, Top 3 Mr. Vietnam 2019",
                    Languages = "Tiếng Việt, Tiếng Anh",
                    PhoneNumber = "0901234567",
                    Email = "minh.trainer@gymmaster.vn",
                    SocialMedia = "@minh_bodybuilding",
                    TotalClients = 150,
                    SuccessStories = 85
                },
                new Trainer
                {
                    Name = "Trần Thị Hương",
                    Specialization = "Giảm cân & Cardio",
                    Bio = "Chuyên gia dinh dưỡng và giảm cân, đã giúp hơn 200 học viên đạt mục tiêu",
                    YearsOfExperience = 7,
                    Rating = 4.8m,
                    IsAvailable = true,
                    Gender = "Nữ",
                    ExpertiseArea = "Giảm cân, Cardio, Dinh dưỡng",
                    Expertise = "Giảm cân khoa học, HIIT Cardio, Tư vấn dinh dưỡng",
                    TrainingStyle = "Năng động, Động lực cao, Theo dõi sát sao",
                    Certifications = "Certified Nutrition Coach, NASM Personal Trainer",
                    Achievements = "Giúp 200+ học viên giảm cân thành công, Chuyên gia dinh dưỡng năm 2021",
                    Languages = "Tiếng Việt",
                    PhoneNumber = "0902345678",
                    Email = "huong.trainer@gymmaster.vn",
                    SocialMedia = "@huong_fitness",
                    TotalClients = 220,
                    SuccessStories = 180
                },
                new Trainer
                {
                    Name = "Lê Hoàng Nam",
                    Specialization = "Yoga & Flexibility",
                    Bio = "Huấn luyện viên yoga chứng chỉ quốc tế, chuyên về phục hồi chức năng",
                    YearsOfExperience = 5,
                    Rating = 4.7m,
                    IsAvailable = true,
                    Gender = "Nam",
                    ExpertiseArea = "Yoga, Pilates, Meditation",
                    Expertise = "Hatha Yoga, Vinyasa Flow, Yin Yoga, Phục hồi chức năng",
                    TrainingStyle = "Nhẹ nhàng, Tập trung tâm trí, Linh hoạt",
                    Certifications = "RYT 500 Yoga Alliance, Pilates Mat Instructor",
                    Achievements = "Giảng viên Yoga tại 5 trung tâm lớn, Chứng chỉ Yoga quốc tế",
                    Languages = "Tiếng Việt, Tiếng Anh",
                    PhoneNumber = "0903456789",
                    Email = "nam.trainer@gymmaster.vn",
                    SocialMedia = "@nam_yoga",
                    TotalClients = 180,
                    SuccessStories = 120
                },
                new Trainer
                {
                    Name = "Phạm Minh Tuấn",
                    Specialization = "CrossFit & HIIT",
                    Bio = "Chuyên gia CrossFit Level 2, tập trung vào tăng sức bền và thể lực tổng hợp",
                    YearsOfExperience = 6,
                    Rating = 4.8m,
                    IsAvailable = true,
                    Gender = "Nam",
                    ExpertiseArea = "CrossFit, HIIT, Functional Training",
                    Expertise = "Olympic Lifting, Gymnastics, Metabolic Conditioning",
                    TrainingStyle = "Cường độ cao, Thử thách bản thân, Đa dạng",
                    Certifications = "CrossFit Level 2 Trainer, NSCA-CPT",
                    Achievements = "Huấn luyện viên CrossFit Games 2022, Top 10 CrossFit Vietnam",
                    Languages = "Tiếng Việt, Tiếng Anh",
                    PhoneNumber = "0904567890",
                    Email = "tuan.trainer@gymmaster.vn",
                    SocialMedia = "@tuan_crossfit",
                    TotalClients = 130,
                    SuccessStories = 95
                },
                new Trainer
                {
                    Name = "Võ Thị Mai",
                    Specialization = "Pilates & Core",
                    Bio = "Huấn luyện viên Pilates chuyên nghiệp, giúp cải thiện tư thế và sức mạnh cốt lõi",
                    YearsOfExperience = 4,
                    Rating = 4.6m,
                    IsAvailable = true,
                    Gender = "Nữ",
                    ExpertiseArea = "Pilates, Core Training, Posture Correction",
                    Expertise = "Pilates Mat, Reformer Pilates, Core Stability",
                    TrainingStyle = "Chính xác, Kiểm soát, Tập trung cốt lõi",
                    Certifications = "STOTT Pilates Certified, Balanced Body Instructor",
                    Achievements = "Giảng viên Pilates tại 3 studio lớn, Chuyên gia phục hồi chức năng",
                    Languages = "Tiếng Việt",
                    PhoneNumber = "0905678901",
                    Email = "mai.trainer@gymmaster.vn",
                    SocialMedia = "@mai_pilates",
                    TotalClients = 110,
                    SuccessStories = 75
                }
            };

            context.Trainers.AddRange(trainers);
            await context.SaveChangesAsync();
        }

        private static async Task SeedStaffAsync(GymDbContext context)
        {
            // Check if staff already exist
            if (await context.Staff.AnyAsync())
            {
                return; // Staff already seeded
            }

            var staff = new List<Staff>
            {
                new Staff
                {
                    FullName = "Nguyễn Văn Quản Lý",
                    Username = "manager",
                    Email = "manager@staff.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("manager123"),
                    PhoneNumber = "0911111111",
                    Role = "Manager",
                    Status = "ACTIVE",
                    Permissions = "[\"Quản lý nhân viên\",\"Quản lý thành viên\",\"Quản lý sản phẩm\",\"Xem báo cáo\"]",
                    Notes = "Quản lý chính của phòng gym",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Staff
                {
                    FullName = "Trần Thị Nhân Viên",
                    Username = "staff01",
                    Email = "staff01@staff.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("staff123"),
                    PhoneNumber = "0922222222",
                    Role = "Staff",
                    Status = "ACTIVE",
                    Permissions = "[\"Quản lý thành viên\",\"Hỗ trợ khách hàng\"]",
                    Notes = "Nhân viên lễ tân",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new Staff
                {
                    FullName = "Lê Văn Huấn Luyện",
                    Username = "pt01",
                    Email = "pt01@staff.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("pt123"),
                    PhoneNumber = "0933333333",
                    Role = "PT",
                    Status = "ACTIVE",
                    Permissions = "[\"Tạo lịch tập\",\"Tư vấn dinh dưỡng\",\"Quản lý học viên\"]",
                    TrainerId = null, // Will be linked later if needed
                    Notes = "Huấn luyện viên cá nhân",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            };

            context.Staff.AddRange(staff);
            await context.SaveChangesAsync();
        }

        private static async Task SeedPostsAsync(GymDbContext context)
        {
            // Check if posts already exist
            if (await context.Posts.AnyAsync())
            {
                return; // Posts already seeded
            }

            var posts = new List<Post>
            {
                new Post
                {
                    Title = "🏆 Khai Trương Phòng Gym Mới - Ưu Đãi Khủng Tháng 1/2026",
                    Summary = "Chào mừng khai trương chi nhánh mới tại Hà Nội với nhiều ưu đãi hấp dẫn dành cho thành viên mới",
                    Content = "<h2>Chào mừng đến với GymMaster!</h2><p>Chúng tôi vô cùng hân hạnh thông báo về việc khai trương chi nhánh mới tại Tầng 3, Tòa nhà Tech Tower, Cầu Giấy, Hà Nội.</p><h3>🎁 Ưu đãi khai trương:</h3><ul><li>Giảm 50% phí ghi danh cho 100 thành viên đầu tiên</li><li>Tặng 1 tháng tập miễn phí khi đăng ký gói 6 tháng</li><li>Miễn phí 3 buổi tập PT cho thành viên mới</li><li>Tặng bộ quà tặng trị giá 500.000đ</li></ul>",
                    Category = "Tin tức",
                    Author = "Admin GymMaster",
                    IsFeatured = true,
                    Tags = "khai trương, ưu đãi, gym mới",
                    IsPublished = true,
                    ViewCount = 156,
                    PublishedAt = DateTime.UtcNow.AddDays(-5),
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                },
                new Post
                {
                    Title = "💪 5 Bài Tập Ngực Hiệu Quả Nhất Cho Người Mới Bắt Đầu",
                    Summary = "Hướng dẫn chi tiết 5 bài tập ngực cơ bản giúp bạn xây dựng nền tảng vững chắc",
                    Content = "<h2>Xây dựng cơ ngực vạm vỡ</h2><p>Cơ ngực là một trong những nhóm cơ quan trọng nhất. Dưới đây là 5 bài tập cơ bản:</p><h3>1. Bench Press (Đẩy tạ nằm)</h3><p>Nằm ngửa trên ghế, nắm tạ rộng hơn vai, hạ tạ xuống ngực rồi đẩy lên. Thực hiện 3-4 sets x 8-12 reps.</p><h3>2. Push-up (Chống đẩy)</h3><p>Bài tập không cần dụng cụ, có thể tập mọi lúc mọi nơi. 3-4 sets x 15-20 reps.</p><h3>3. Dumbbell Fly</h3><p>Tập trung vào việc kéo giãn và co cơ ngực. 3 sets x 10-12 reps.</p>",
                    Category = "Hướng dẫn",
                    Author = "HLV Minh Tuấn",
                    IsFeatured = true,
                    Tags = "tập ngực, hướng dẫn, người mới",
                    IsPublished = true,
                    ViewCount = 234,
                    PublishedAt = DateTime.UtcNow.AddDays(-4),
                    CreatedAt = DateTime.UtcNow.AddDays(-4)
                },
                new Post
                {
                    Title = "🥗 Thực Đơn Tăng Cơ Giảm Mỡ Trong 7 Ngày",
                    Summary = "Chế độ ăn khoa học giúp bạn tăng cơ hiệu quả mà vẫn giảm được mỡ thừa",
                    Content = "<h2>Dinh dưỡng là chìa khóa thành công</h2><p>70% kết quả đến từ chế độ ăn, 30% từ tập luyện.</p><h3>Bữa sáng (7h):</h3><ul><li>5 lòng trắng trứng + 2 quả trứng nguyên quả</li><li>100g yến mạch</li><li>1 quả chuối</li></ul><h3>Bữa trưa (12h30):</h3><ul><li>200g ức gà</li><li>150g gạo lứt</li><li>Rau xanh thoải mái</li></ul><h3>Lưu ý:</h3><ul><li>Uống đủ 3-4 lít nước mỗi ngày</li><li>Ăn mỗi 2-3 tiếng một lần</li><li>Tránh đồ chiên rán, đồ ngọt</li></ul>",
                    Category = "Dinh dưỡng",
                    Author = "Chuyên gia Lan Anh",
                    IsFeatured = true,
                    Tags = "dinh dưỡng, thực đơn, tăng cơ",
                    IsPublished = true,
                    ViewCount = 189,
                    PublishedAt = DateTime.UtcNow.AddDays(-3),
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },
                new Post
                {
                    Title = "🏅 Chúc Mừng Anh Nguyễn Văn A - Giảm 20kg Trong 4 Tháng",
                    Summary = "Câu chuyện truyền cảm hứng về hành trình giảm cân thành công",
                    Content = "<h2>Từ 95kg xuống 75kg - Hành trình đáng tự hào</h2><p>Anh Nguyễn Văn A, 32 tuổi, đã hoàn thành xuất sắc hành trình giảm cân của mình tại GymMaster.</p><h3>📊 Thông tin:</h3><ul><li>Cân nặng ban đầu: 95kg</li><li>Cân nặng hiện tại: 75kg</li><li>Thời gian: 4 tháng</li><li>Giảm: 20kg</li></ul><h3>💪 Bí quyết thành công:</h3><p>1. Kỷ luật tuyệt đối: Tập 5 ngày/tuần, không bỏ buổi nào.</p><p>2. Chế độ ăn khoa học: Theo dõi calories, ăn đủ protein, giảm carb.</p><p>3. Nghỉ ngơi hợp lý: Ngủ đủ 8 tiếng mỗi đêm.</p>",
                    Category = "Thành tích",
                    Author = "Admin GymMaster",
                    IsFeatured = true,
                    Tags = "thành tích, giảm cân, truyền cảm hứng",
                    IsPublished = true,
                    ViewCount = 312,
                    PublishedAt = DateTime.UtcNow.AddDays(-2),
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new Post
                {
                    Title = "🎉 Giải Thi Đấu Bodybuilding GymMaster Championship 2026",
                    Summary = "Đăng ký tham gia giải thi đấu thể hình lớn nhất năm với tổng giải thưởng 100 triệu đồng",
                    Content = "<h2>Sự kiện thể hình lớn nhất năm</h2><p>GymMaster tự hào tổ chức giải thi đấu Bodybuilding Championship 2026!</p><h3>🏆 Hạng mục thi đấu:</h3><ul><li>Men's Physique: Dành cho nam giới</li><li>Classic Bodybuilding: Thể hình cổ điển</li><li>Women's Bikini: Dành cho nữ giới</li></ul><h3>💰 Giải thưởng:</h3><ul><li>Giải Nhất: 30 triệu đồng + Cúp vàng</li><li>Giải Nhì: 20 triệu đồng + Cúp bạc</li><li>Giải Ba: 10 triệu đồng + Cúp đồng</li></ul><h3>📅 Thông tin:</h3><ul><li>Thời gian: 15/03/2026</li><li>Địa điểm: Nhà thi đấu Quân khu 7, TP.HCM</li><li>Đăng ký: Từ nay đến 28/02/2026</li></ul>",
                    Category = "Sự kiện",
                    Author = "Ban Tổ Chức",
                    IsFeatured = true,
                    Tags = "sự kiện, thi đấu, bodybuilding",
                    IsPublished = true,
                    ViewCount = 278,
                    PublishedAt = DateTime.UtcNow.AddDays(-1),
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                },
                new Post
                {
                    Title = "🦵 Bài Tập Chân Toàn Diện - Xây Dựng Đôi Chân Vạm Vỡ",
                    Summary = "Hướng dẫn chi tiết các bài tập chân hiệu quả nhất",
                    Content = "<h2>Ngày tập chân - Ngày quan trọng nhất</h2><p>Nhiều người bỏ qua tập chân, nhưng đây lại là nhóm cơ lớn nhất cơ thể.</p><h3>1. Squat (Gánh tạ ngồi xổm)</h3><p>Vua của các bài tập chân. Đứng thẳng, chân rộng bằng vai, gánh tạ lên vai, ngồi xổm xuống. 4 sets x 8-10 reps.</p><h3>2. Leg Press (Đạp tạ chân)</h3><p>Bài tập an toàn cho người mới. Ngồi trên máy, chân đặt lên bệ, đẩy bệ ra xa. 4 sets x 12-15 reps.</p><h3>3. Lunges (Chùng chân)</h3><p>Tập cân bằng và sức mạnh. Bước một chân ra trước, hạ người xuống. 3 sets x 12 reps mỗi chân.</p>",
                    Category = "Hướng dẫn",
                    Author = "HLV Đức Anh",
                    IsFeatured = false,
                    Tags = "tập chân, squat, hướng dẫn",
                    IsPublished = true,
                    ViewCount = 167,
                    PublishedAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                },
                new Post
                {
                    Title = "🔥 Cardio Hay Tạ - Nên Tập Gì Để Giảm Mỡ Hiệu Quả?",
                    Summary = "Phân tích chi tiết ưu nhược điểm của cardio và tập tạ trong việc giảm mỡ",
                    Content = "<h2>Cuộc chiến giữa Cardio và Tạ</h2><p>Đây là câu hỏi được hỏi nhiều nhất tại phòng gym.</p><h3>💨 Cardio:</h3><p>Ưu điểm: Đốt cháy calories nhanh, tốt cho tim mạch, dễ thực hiện.</p><p>Nhược điểm: Có thể làm mất cơ nếu tập quá nhiều.</p><h3>💪 Tập Tạ:</h3><p>Ưu điểm: Xây dựng cơ bắp, tăng tỷ lệ đốt cháy, giữ được cơ khi giảm cân.</p><p>Nhược điểm: Cần thời gian học kỹ thuật.</p><h3>✅ Kết luận:</h3><p>Kết hợp cả hai! 70% tạ + 30% cardio là tỷ lệ vàng.</p>",
                    Category = "Hướng dẫn",
                    Author = "HLV Minh Tuấn",
                    IsFeatured = false,
                    Tags = "cardio, tạ, giảm mỡ",
                    IsPublished = true,
                    ViewCount = 145,
                    PublishedAt = DateTime.UtcNow.AddHours(-12),
                    CreatedAt = DateTime.UtcNow.AddHours(-12)
                },
                new Post
                {
                    Title = "🌟 Top 5 Sai Lầm Phổ Biến Của Người Mới Tập Gym",
                    Summary = "Tránh những sai lầm này để có kết quả tập luyện tốt nhất",
                    Content = "<h2>5 Sai Lầm Cần Tránh</h2><h3>1. Không khởi động</h3><p>Khởi động giúp cơ thể sẵn sàng, tránh chấn thương. Dành 5-10 phút khởi động trước mỗi buổi tập.</p><h3>2. Tập quá nặng ngay từ đầu</h3><p>Bắt đầu với trọng lượng nhẹ, tập đúng kỹ thuật trước, sau đó mới tăng dần.</p><h3>3. Bỏ qua tập chân</h3><p>Chân là nhóm cơ lớn nhất, tập chân giúp tăng hormone tăng trưởng tự nhiên.</p><h3>4. Không nghỉ ngơi đủ</h3><p>Cơ bắp phát triển khi nghỉ ngơi, không phải khi tập. Ngủ đủ 7-8 tiếng mỗi đêm.</p><h3>5. Ăn uống không khoa học</h3><p>70% kết quả đến từ chế độ ăn. Ăn đủ protein, carb, chất béo lành mạnh.</p>",
                    Category = "Hướng dẫn",
                    Author = "HLV Lan Anh",
                    IsFeatured = true,
                    Tags = "sai lầm, người mới, tips",
                    IsPublished = true,
                    ViewCount = 198,
                    PublishedAt = DateTime.UtcNow.AddHours(-6),
                    CreatedAt = DateTime.UtcNow.AddHours(-6)
                },
                new Post
                {
                    Title = "🎯 Lịch Tập 4 Ngày/Tuần Cho Người Bận Rộn",
                    Summary = "Lịch tập tối ưu giúp bạn vẫn có kết quả dù chỉ tập 4 ngày/tuần",
                    Content = "<h2>Lịch Tập Hiệu Quả</h2><h3>Thứ 2: Ngực + Vai</h3><ul><li>Bench Press: 4x8-10</li><li>Incline Dumbbell Press: 3x10-12</li><li>Shoulder Press: 4x8-10</li><li>Lateral Raises: 3x12-15</li></ul><h3>Thứ 4: Lưng + Tay sau</h3><ul><li>Deadlift: 4x6-8</li><li>Pull-ups: 3x8-10</li><li>Barbell Rows: 3x10-12</li><li>Tricep Dips: 3x10-12</li></ul><h3>Thứ 6: Chân</h3><ul><li>Squat: 4x8-10</li><li>Leg Press: 3x12-15</li><li>Leg Curl: 3x12-15</li><li>Calf Raises: 4x15-20</li></ul><h3>Thứ 7: Tay trước + Bụng</h3><ul><li>Barbell Curl: 4x10-12</li><li>Hammer Curl: 3x12-15</li><li>Plank: 3x60s</li><li>Crunches: 3x20</li></ul>",
                    Category = "Hướng dẫn",
                    Author = "HLV Đức Anh",
                    IsFeatured = true,
                    Tags = "lịch tập, 4 ngày, hiệu quả",
                    IsPublished = true,
                    ViewCount = 223,
                    PublishedAt = DateTime.UtcNow.AddHours(-3),
                    CreatedAt = DateTime.UtcNow.AddHours(-3)
                },
                new Post
                {
                    Title = "💊 Thực Phẩm Bổ Sung - Có Nên Dùng Không?",
                    Summary = "Hướng dẫn chi tiết về các loại thực phẩm bổ sung phổ biến",
                    Content = "<h2>Thực Phẩm Bổ Sung Cần Thiết</h2><h3>1. Whey Protein</h3><p>Cần thiết: ⭐⭐⭐⭐⭐</p><p>Giúp bổ sung protein nhanh chóng sau tập. Uống 1 scoop sau tập và 1 scoop trước khi ngủ.</p><h3>2. Creatine</h3><p>Cần thiết: ⭐⭐⭐⭐</p><p>Tăng sức mạnh và sức bền. Dùng 5g mỗi ngày, uống bất cứ lúc nào.</p><h3>3. BCAA</h3><p>Cần thiết: ⭐⭐⭐</p><p>Giảm mệt mỏi, bảo vệ cơ. Uống trong lúc tập.</p><h3>4. Pre-Workout</h3><p>Cần thiết: ⭐⭐</p><p>Tăng năng lượng trước tập. Không bắt buộc, có thể thay bằng cà phê.</p><h3>⚠️ Lưu ý:</h3><p>Thực phẩm bổ sung chỉ là phụ, quan trọng nhất vẫn là chế độ ăn uống và tập luyện đúng cách!</p>",
                    Category = "Dinh dưỡng",
                    Author = "Chuyên gia Lan Anh",
                    IsFeatured = false,
                    Tags = "thực phẩm bổ sung, whey, creatine",
                    IsPublished = true,
                    ViewCount = 176,
                    PublishedAt = DateTime.UtcNow.AddHours(-1),
                    CreatedAt = DateTime.UtcNow.AddHours(-1)
                }
            };

            context.Posts.AddRange(posts);
            await context.SaveChangesAsync();
        }

        private static async Task SeedMembershipPlansAsync(GymDbContext context)
        {
            // Check if membership plans already exist
            if (await context.MembershipPlans.AnyAsync())
            {
                return; // Membership plans already seeded
            }

            var membershipPlans = new List<MembershipPlan>
            {
                new MembershipPlan
                {
                    Name = "GÓI 1 NGÀY",
                    Description = "Trải nghiệm 1 ngày tập luyện tại phòng gym",
                    Price = 50000,
                    DurationDays = 1,
                    Features = "[\"Tập luyện 1 ngày\",\"Sử dụng thiết bị cơ bản\",\"Phòng tắm & tủ đồ\",\"Wifi miễn phí\",\"Nước uống miễn phí\"]",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new MembershipPlan
                {
                    Name = "GÓI 1 THÁNG",
                    Description = "Gói tập 1 tháng cho người mới bắt đầu",
                    Price = 500000,
                    DurationDays = 30,
                    Features = "[\"Tập luyện không giới hạn trong 1 tháng\",\"Sử dụng tất cả thiết bị\",\"Tham gia lớp nhóm\",\"Phòng tắm & tủ đồ\",\"Wifi miễn phí\",\"Nước uống miễn phí\"]",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new MembershipPlan
                {
                    Name = "GÓI 3 THÁNG",
                    Description = "Gói tập 3 tháng với nhiều ưu đãi",
                    Price = 1200000,
                    DurationDays = 90,
                    Features = "[\"Tập luyện không giới hạn trong 3 tháng\",\"Tất cả quyền lợi gói 1 tháng\",\"Tư vấn chế độ ăn\",\"1 buổi PT miễn phí\",\"Giảm 10% sản phẩm tại store\",\"Ưu tiên đặt lịch\"]",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                },
                new MembershipPlan
                {
                    Name = "GÓI 1 NĂM",
                    Description = "Gói tập 1 năm - Tiết kiệm nhất",
                    Price = 3500000,
                    DurationDays = 365,
                    Features = "[\"Tập luyện không giới hạn cả năm\",\"Tất cả quyền lợi gói 3 tháng\",\"5 buổi PT miễn phí\",\"Tư vấn dinh dưỡng chuyên sâu\",\"Giảm 20% sản phẩm tại store\",\"Tặng áo thun + bình lắc\",\"Ưu tiên cao nhất\",\"Tham gia sự kiện độc quyền\"]",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                }
            };

            context.MembershipPlans.AddRange(membershipPlans);
            await context.SaveChangesAsync();
        }
    }
}

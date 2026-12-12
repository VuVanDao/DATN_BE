using DATN_BE.Modules.Identity.Domain.Entities;
using DATN_BE.Modules.Security.Domain.Entities;
using DATN_BE.Shared.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace DATN_BE.Shared.Infrastructure.Persistence.Seeding
{
    internal static class IdentityDemoSeeder
    {
        public const string DefaultDemoPassword = "Test@123456";

        public static async Task SeedAsync(ApplicationDbContext context, DemoSeedContext seed)
        {
            var roles = await context.Roles.ToListAsync();
            foreach (var role in roles)
            {
                seed.Roles[role.Name] = role;
            }

            var admin = await context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Username == "admin" || u.Email == "admin@gmail.com");
            if (admin != null)
            {
                seed.Users["admin"] = admin;
            }

            var userRoleId = seed.Role(RoleConstants.User).Id;
            var sharedHash = BCrypt.Net.BCrypt.HashPassword(DefaultDemoPassword);
            var now = seed.Now;

            var userSpecs = new[]
            {
                ("minh",  "minh.nguyen@techflow.vn", "minh.nguyen", "Tech Lead & Kiến trúc sư hệ thống tại TechFlow Engineering.", true,  60),
                ("lan",   "lan.tran@techflow.vn",    "lan.tran",    "Product Manager phụ trách lộ trình sản phẩm TaskFlow.",        true,  58),
                ("hung",  "hung.le@techflow.vn",     "hung.le",     "Senior Backend Engineer (.NET 8, PostgreSQL, SignalR).",       true,  56),
                ("thao",  "thao.pham@techflow.vn",   "thao.pham",   "Senior Frontend Engineer (Angular, Tailwind CSS, CDK).",       true,  55),
                ("duc",   "duc.hoang@techflow.vn",   "duc.hoang",   "Fullstack Developer phụ trách tính năng Kanban và Backlog.",   true,  52),
                ("ngoc",  "ngoc.vu@techflow.vn",     "ngoc.vu",     "QA Engineer chuyên kiểm thử tự động và quy trình Agile.",      true,  50),
                ("khanh", "khanh.do@techflow.vn",    "khanh.do",    "UI/UX Designer thiết kế hệ thống giao diện và trải nghiệm.",   true,  48),
                ("tuan",  "tuan.bui@techflow.vn",    "tuan.bui",    "DevOps & Cloud Engineer phụ trách CI/CD, Docker và giám sát.", true,  46),
                ("mai",   "mai.dang@techflow.vn",    "mai.dang",    "AI/Data Engineer xây dựng RAG, pgvector và Text-to-SQL.",      true,  44),
                ("nam",   "nam.ngo@techflow.vn",     "nam.ngo",     "Frontend & Mobile Developer hỗ trợ đa nền tảng.",              true,  42),
                ("huong", "huong.ly@novastudio.vn",  "huong.ly",    "Founder & Giám đốc sáng tạo tại Nova Digital Studio.",         true,  40),
                ("quang", "quang.dinh@novastudio.vn","quang.dinh",  "Marketing Lead điều phối chiến dịch ra mắt sản phẩm.",         true,  38),
                ("vy",    "vy.truong@techflow.vn",   "vy.truong",   "Business Analyst & Điều phối nhóm nghiên cứu ĐATN.",           true,  35),
                // 2 tài khoản bị khóa để test màn hình Admin (khóa/mở khóa, lọc IsActive = false, phân trang)
                ("son",   "son.ho@techflow.vn",      "son.ho",      "Cựu cộng tác viên Backend (tài khoản đã tạm khóa).",           false, 50),
                ("linh",  "linh.cao@novastudio.vn",  "linh.cao",    "Cộng tác viên nội dung chờ kích hoạt tài khoản.",              false, 12)
            };

            var newUsers = new List<User>();
            foreach (var (key, email, username, bio, isActive, daysAgo) in userSpecs)
            {
                var user = new User
                {
                    Id = Guid.NewGuid(),
                    Email = email,
                    Username = username,
                    PasswordHash = sharedHash,
                    AvatarUrl = null,
                    Bio = bio,
                    IsActive = isActive,
                    RoleId = userRoleId,
                    CreatedAt = now.AddDays(-daysAgo),
                    UpdatedAt = now.AddDays(-Math.Max(1, daysAgo - 5))
                };
                seed.Users[key] = user;
                newUsers.Add(user);
            }

            await context.Users.AddRangeAsync(newUsers);
            await context.SaveChangesAsync();

            // Seed LoginHistories (30 bản ghi — đủ thành công, sai mật khẩu, tài khoản bị khóa, nhiều thiết bị/IP)
            var loginSpecs = new (string UserKey, string Ip, string Agent, bool Success, string? Reason, double HoursAgo)[]
            {
                ("minh",  "113.190.24.15",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 1.5),
                ("minh",  "113.190.24.15",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 26),
                ("minh",  "171.244.18.92",  "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_5) Safari/605.1.15", true, null, 52),
                ("minh",  "171.244.18.92",  "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_5) Safari/605.1.15", false, "Email hoặc mật khẩu không chính xác.", 52.1),
                ("minh",  "113.190.24.15",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Edg/131.0.0.0",    true,  null, 120),
                ("lan",   "14.232.104.77",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 2),
                ("lan",   "14.232.104.77",  "Mozilla/5.0 (iPhone; CPU iPhone OS 17_6) Mobile Safari",     true,  null, 28),
                ("lan",   "14.232.104.77",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", false, "Email hoặc mật khẩu không chính xác.", 74),
                ("lan",   "14.232.104.77",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 73.9),
                ("hung",  "42.113.88.19",   "Mozilla/5.0 (X11; Linux x86_64) Firefox/132.0",              true,  null, 0.8),
                ("hung",  "42.113.88.19",   "Mozilla/5.0 (X11; Linux x86_64) Firefox/132.0",              true,  null, 24),
                ("hung",  "42.113.88.19",   "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 96),
                ("thao",  "27.72.145.33",   "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_6) Chrome/131.0",  true,  null, 3.2),
                ("thao",  "27.72.145.33",   "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_6) Chrome/131.0",  true,  null, 48),
                ("thao",  "27.72.145.33",   "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_6) Chrome/131.0",  false, "Email hoặc mật khẩu không chính xác.", 110),
                ("duc",   "118.70.12.64",   "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 4.5),
                ("duc",   "118.70.12.64",   "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 36),
                ("ngoc",  "115.79.55.201",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Edg/131.0.0.0",    true,  null, 5),
                ("ngoc",  "115.79.55.201",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Edg/131.0.0.0",    true,  null, 62),
                ("khanh", "123.24.91.108",  "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_5) Safari/605.1.15", true, null, 6),
                ("tuan",  "103.142.26.44",  "Mozilla/5.0 (X11; Ubuntu; Linux x86_64) Chrome/131.0.0.0",   true,  null, 7),
                ("mai",   "113.161.73.19",  "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 3),
                ("nam",   "14.169.33.80",   "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_4) Chrome/130.0",  true,  null, 9),
                ("huong", "171.255.192.11", "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_6) Safari/605.1.15", true, null, 2.5),
                ("huong", "171.255.192.11", "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_6) Safari/605.1.15", true, null, 42),
                ("quang", "116.97.44.52",   "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 5.5),
                ("vy",    "27.67.89.140",   "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Edg/131.0.0.0",    true,  null, 4),
                ("son",   "113.190.99.210", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/130.0.0.0", false, "Tài khoản đang bị khóa.", 18),
                ("son",   "113.190.99.210", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/130.0.0.0", false, "Tài khoản đang bị khóa.", 45),
                ("admin", "127.0.0.1",      "Mozilla/5.0 (Windows NT 10.0; Win64; x64) Chrome/131.0.0.0", true,  null, 1)
            };

            var loginHistories = new List<LoginHistory>();
            foreach (var (userKey, ip, agent, success, reason, hoursAgo) in loginSpecs)
            {
                if (!seed.Users.TryGetValue(userKey, out var u)) continue;
                var ts = now.AddHours(-hoursAgo);
                loginHistories.Add(new LoginHistory
                {
                    Id = Guid.NewGuid(),
                    UserId = u.Id,
                    EmailAttempted = u.Email,
                    IpAddress = ip,
                    UserAgent = agent,
                    IsSuccess = success,
                    FailureReason = reason,
                    CreatedAt = ts,
                    UpdatedAt = ts
                });
            }

            await context.LoginHistories.AddRangeAsync(loginHistories);
            await context.SaveChangesAsync();
        }
    }
}

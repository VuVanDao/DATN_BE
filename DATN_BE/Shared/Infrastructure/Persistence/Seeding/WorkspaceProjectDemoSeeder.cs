using DATN_BE.Modules.ProjectManagement.Domain.Entities;
using DATN_BE.Modules.ProjectManagement.Domain.Enum;
using DATN_BE.Modules.Workspaces.Domain.Entities;
using DATN_BE.Shared.Domain.Constants;

namespace DATN_BE.Shared.Infrastructure.Persistence.Seeding
{
    internal static class WorkspaceProjectDemoSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context, DemoSeedContext seed)
        {
            var now = seed.Now;
            var wsOwnerRoleId = seed.Role(RoleConstants.WorkspaceOwner).Id;
            var wsMemberRoleId = seed.Role(RoleConstants.WorkspaceMember).Id;
            var projLeaderRoleId = seed.Role(RoleConstants.ProjectLeader).Id;
            var projMemberRoleId = seed.Role(RoleConstants.ProjectMember).Id;

            // 1. Workspaces (3 Không gian làm việc để test đa Workspace & phân quyền cô lập)
            var wsTechFlow = new Workspace
            {
                Id = Guid.NewGuid(),
                Name = "TechFlow Engineering",
                Slug = "techflow-engineering",
                Description = "Không gian làm việc chính của khối Kỹ thuật & Sản phẩm — phát triển nền tảng quản lý công việc tích hợp AI.",
                OwnerId = seed.User("minh").Id,
                CreatedAt = now.AddDays(-55),
                UpdatedAt = now.AddDays(-2)
            };

            var wsNova = new Workspace
            {
                Id = Guid.NewGuid(),
                Name = "Nova Digital Studio",
                Slug = "nova-digital-studio",
                Description = "Không gian sáng tạo nội dung, thiết kế thương hiệu và triển khai chiến dịch marketing số.",
                OwnerId = seed.User("huong").Id,
                CreatedAt = now.AddDays(-38),
                UpdatedAt = now.AddDays(-3)
            };

            var wsDatn = new Workspace
            {
                Id = Guid.NewGuid(),
                Name = "Phòng Nghiên cứu ĐATN",
                Slug = "phong-nghien-cuu-datn",
                Description = "Không gian tổng hợp tài liệu khóa luận, kịch bản bảo vệ và kiểm thử nghiệm thu Đồ án Tốt nghiệp.",
                OwnerId = seed.User("vy").Id,
                CreatedAt = now.AddDays(-30),
                UpdatedAt = now.AddDays(-1)
            };

            seed.Workspaces["techflow"] = wsTechFlow;
            seed.Workspaces["nova"] = wsNova;
            seed.Workspaces["datn"] = wsDatn;

            await context.Workspaces.AddRangeAsync(wsTechFlow, wsNova, wsDatn);

            // 2. WorkspaceMembers
            var workspaceMembers = new List<WorkspaceMember>();

            void AddWsMembers(Workspace ws, string ownerKey, params (string Key, int DaysAgo)[] members)
            {
                workspaceMembers.Add(new WorkspaceMember
                {
                    WorkspaceId = ws.Id,
                    UserId = seed.User(ownerKey).Id,
                    RoleId = wsOwnerRoleId,
                    JoinAt = ws.CreatedAt
                });
                foreach (var (key, daysAgo) in members)
                {
                    workspaceMembers.Add(new WorkspaceMember
                    {
                        WorkspaceId = ws.Id,
                        UserId = seed.User(key).Id,
                        RoleId = wsMemberRoleId,
                        JoinAt = now.AddDays(-daysAgo)
                    });
                }
            }

            AddWsMembers(wsTechFlow, "minh",
                ("lan", 54), ("hung", 53), ("thao", 52), ("duc", 50),
                ("ngoc", 48), ("khanh", 47), ("tuan", 45), ("mai", 43),
                ("nam", 40), ("vy", 34));

            // khanh và nam tham gia cả 2 Workspace để test chuyển đổi Workspace
            AddWsMembers(wsNova, "huong",
                ("quang", 37), ("khanh", 35), ("nam", 33));

            AddWsMembers(wsDatn, "vy",
                ("minh", 29), ("mai", 28), ("duc", 27));

            await context.WorkspaceMembers.AddRangeAsync(workspaceMembers);

            // 3. Projects (5 Dự án)
            var projTaskFlow = new Project
            {
                Id = Guid.NewGuid(),
                Name = "Hệ thống Quản lý Công việc TaskFlow",
                ProjectKey = "TF",
                Description = "Dự án cốt lõi xây dựng Kanban, Scrum Sprint, phụ thuộc công việc, thông báo realtime và báo cáo năng suất.",
                WorkspaceId = wsTechFlow.Id,
                CreatedById = seed.User("minh").Id,
                CreatedAt = now.AddDays(-50),
                UpdatedAt = now.AddDays(-1)
            };

            var projAi = new Project
            {
                Id = Guid.NewGuid(),
                Name = "Trợ lý AI & Tìm kiếm RAG",
                ProjectKey = "AI",
                Description = "Tích hợp Semantic Kernel, pgvector RAG trên tài liệu dự án, gợi ý chia nhỏ task và Text-to-SQL.",
                WorkspaceId = wsTechFlow.Id,
                CreatedById = seed.User("minh").Id,
                CreatedAt = now.AddDays(-32),
                UpdatedAt = now.AddDays(-1)
            };

            var projOps = new Project
            {
                Id = Guid.NewGuid(),
                Name = "Hạ tầng Cloud & Bảo mật",
                ProjectKey = "OPS",
                Description = "Chuẩn hóa CI/CD, container hóa Docker, sao lưu PostgreSQL và giám sát hiệu năng hệ thống.",
                WorkspaceId = wsTechFlow.Id,
                CreatedById = seed.User("minh").Id,
                CreatedAt = now.AddDays(-28),
                UpdatedAt = now.AddDays(-2)
            };

            var projMkt = new Project
            {
                Id = Guid.NewGuid(),
                Name = "Chiến dịch Ra mắt Sản phẩm Q4",
                ProjectKey = "MKT",
                Description = "Kế hoạch truyền thông, thiết kế Landing Page, sản xuất video giới thiệu và theo dõi chuyển đổi.",
                WorkspaceId = wsNova.Id,
                CreatedById = seed.User("huong").Id,
                CreatedAt = now.AddDays(-26),
                UpdatedAt = now.AddDays(-1)
            };

            var projDatn = new Project
            {
                Id = Guid.NewGuid(),
                Name = "Tài liệu & Bảo vệ Đồ án Tốt nghiệp",
                ProjectKey = "DATN",
                Description = "Theo dõi tiến độ viết báo cáo khóa luận, vẽ sơ đồ kiến trúc, chuẩn bị slide và kịch bản demo hội đồng.",
                WorkspaceId = wsDatn.Id,
                CreatedById = seed.User("vy").Id,
                CreatedAt = now.AddDays(-25),
                UpdatedAt = now.AddDays(-1)
            };

            seed.Projects["tf"] = projTaskFlow;
            seed.Projects["ai"] = projAi;
            seed.Projects["ops"] = projOps;
            seed.Projects["mkt"] = projMkt;
            seed.Projects["datn"] = projDatn;

            await context.Projects.AddRangeAsync(projTaskFlow, projAi, projOps, projMkt, projDatn);

            // 4. ProjectMembers (kèm JobTitle thực tế)
            var projectMembers = new List<ProjectMember>();

            void AddProjMembers(Project proj, params (string UserKey, bool IsLeader, string JobTitle, int DaysAgo)[] members)
            {
                foreach (var (userKey, isLeader, jobTitle, daysAgo) in members)
                {
                    projectMembers.Add(new ProjectMember
                    {
                        ProjectId = proj.Id,
                        UserId = seed.User(userKey).Id,
                        RoleId = isLeader ? projLeaderRoleId : projMemberRoleId,
                        JobTitle = jobTitle,
                        JoinedAt = now.AddDays(-daysAgo)
                    });
                }
            }

            AddProjMembers(projTaskFlow,
                ("lan",   true,  "Product Manager",            50),
                ("minh",  false, "Tech Lead / Kiến trúc sư",   50),
                ("hung",  false, "Senior Backend Engineer",    49),
                ("thao",  false, "Senior Frontend Engineer",   49),
                ("duc",   false, "Fullstack Developer",        48),
                ("ngoc",  false, "QA / Automation Engineer",   47),
                ("khanh", false, "UI/UX Designer",             46),
                ("tuan",  false, "DevOps Engineer",            44));

            AddProjMembers(projAi,
                ("hung", true,  "AI Tech Lead",          32),
                ("mai",  false, "AI / Data Engineer",    31),
                ("thao", false, "Frontend Engineer",     30),
                ("duc",  false, "Backend Developer",     30),
                ("ngoc", false, "QA Engineer",           28));

            AddProjMembers(projOps,
                ("tuan", true,  "DevOps Lead",           28),
                ("minh", false, "System Architect",      28),
                ("hung", false, "Backend Engineer",      26),
                ("nam",  false, "Frontend Support",      24));

            AddProjMembers(projMkt,
                ("quang", true,  "Marketing Lead",       26),
                ("huong", false, "Creative Director",    26),
                ("khanh", false, "UI/UX Designer",       25),
                ("nam",   false, "Landing Page Dev",     24));

            AddProjMembers(projDatn,
                ("vy",   true,  "Chủ nhiệm Đề tài / BA", 25),
                ("minh", false, "Phụ trách Kiến trúc",   25),
                ("mai",  false, "Phụ trách Chương AI",   24),
                ("duc",  false, "Phụ trách Kịch bản Demo", 24));

            await context.ProjectMembers.AddRangeAsync(projectMembers);

            // 5. Boards & Columns (7 Boards — đủ Scrum & Kanban)
            var boards = new List<Board>();
            var columns = new List<Column>();

            void AddBoard(
                string boardKey,
                Project project,
                string title,
                string slug,
                BoardType type,
                int daysAgo,
                params (string Title, bool IsDone)[] colSpecs)
            {
                var board = new Board
                {
                    Id = Guid.NewGuid(),
                    Title = title,
                    Slug = slug,
                    Type = type,
                    ProjectId = project.Id,
                    CreatedAt = now.AddDays(-daysAgo),
                    UpdatedAt = now.AddDays(-1)
                };
                seed.Boards[boardKey] = board;
                boards.Add(board);

                var cols = new List<Column>();
                for (int i = 0; i < colSpecs.Length; i++)
                {
                    var col = new Column
                    {
                        Id = Guid.NewGuid(),
                        Title = colSpecs[i].Title,
                        Position = i,
                        IsDoneColumn = colSpecs[i].IsDone,
                        BoardId = board.Id,
                        CreatedAt = now.AddDays(-daysAgo),
                        UpdatedAt = now.AddDays(-daysAgo)
                    };
                    cols.Add(col);
                    columns.Add(col);
                }
                seed.BoardColumns[boardKey] = cols;
            }

            AddBoard("tf-scrum", projTaskFlow,
                "Bảng Scrum — Phát triển Core", "bang-scrum-phat-trien-core", BoardType.Scrum, 49,
                ("Cần làm", false), ("Đang thực hiện", false), ("Chờ duyệt (Review)", false), ("Kiểm thử QA", false), ("Hoàn thành", true));

            AddBoard("tf-kanban", projTaskFlow,
                "Bảng Kanban — Vận hành & Sửa lỗi", "bang-kanban-van-hanh-sua-loi", BoardType.Kanban, 45,
                ("Tiếp nhận", false), ("Đang xử lý", false), ("Kiểm tra lại", false), ("Đã xử lý", true));

            AddBoard("ai-scrum", projAi,
                "Bảng Scrum — AI Engine & RAG", "bang-scrum-ai-engine-rag", BoardType.Scrum, 31,
                ("Cần làm", false), ("Đang phát triển", false), ("Đánh giá mô hình", false), ("Hoàn thành", true));

            AddBoard("ops-kanban", projOps,
                "Bảng Kanban — DevOps & CI/CD", "bang-kanban-devops-cicd", BoardType.Kanban, 27,
                ("Đề xuất", false), ("Đang triển khai", false), ("Giám sát", false), ("Hoàn tất", true));

            AddBoard("mkt-kanban", projMkt,
                "Bảng Kanban — Nội dung & Truyền thông", "bang-kanban-noi-dung-truyen-thong", BoardType.Kanban, 25,
                ("Ý tưởng", false), ("Đang sản xuất", false), ("Chờ duyệt", false), ("Đã xuất bản", true));

            AddBoard("mkt-scrum", projMkt,
                "Bảng Scrum — Landing Page & Tracking", "bang-scrum-landing-page-tracking", BoardType.Scrum, 24,
                ("Cần làm", false), ("Đang làm", false), ("Review", false), ("Hoàn thành", true));

            AddBoard("datn-kanban", projDatn,
                "Bảng Kanban — Tiến độ Khóa luận", "bang-kanban-tien-do-khoa-luan", BoardType.Kanban, 24,
                ("Kế hoạch", false), ("Đang viết", false), ("Giảng viên góp ý", false), ("Hoàn thiện", true));

            await context.Boards.AddRangeAsync(boards);
            await context.Columns.AddRangeAsync(columns);

            // 6. UserBoardPreferences (ghim & xem gần đây cho GetMyBoards)
            var prefSpecs = new (string UserKey, string BoardKey, bool IsPinned, double HoursAgo)[]
            {
                ("minh",  "tf-scrum",    true,  0.5),
                ("minh",  "tf-kanban",   true,  2),
                ("minh",  "ops-kanban",  false, 8),
                ("minh",  "datn-kanban", false, 18),
                ("lan",   "tf-scrum",    true,  0.3),
                ("lan",   "tf-kanban",   true,  3),
                ("hung",  "tf-scrum",    true,  1),
                ("hung",  "ai-scrum",    true,  0.4),
                ("hung",  "ops-kanban",  false, 12),
                ("thao",  "tf-scrum",    true,  1.2),
                ("thao",  "ai-scrum",    false, 6),
                ("duc",   "tf-scrum",    true,  2.5),
                ("duc",   "datn-kanban", true,  5),
                ("ngoc",  "tf-kanban",   true,  1.5),
                ("ngoc",  "tf-scrum",    false, 4),
                ("mai",   "ai-scrum",    true,  0.6),
                ("mai",   "datn-kanban", true,  9),
                ("tuan",  "ops-kanban",  true,  1.8),
                ("huong", "mkt-kanban",  true,  1),
                ("huong", "mkt-scrum",   false, 7),
                ("quang", "mkt-kanban",  true,  0.7),
                ("quang", "mkt-scrum",   true,  2),
                ("vy",    "datn-kanban", true,  0.5)
            };

            var preferences = prefSpecs.Select(p => new UserBoardPreference
            {
                UserId = seed.User(p.UserKey).Id,
                BoardId = seed.Board(p.BoardKey).Id,
                IsPinned = p.IsPinned,
                LastViewedAt = now.AddHours(-p.HoursAgo)
            }).ToList();

            await context.UserBoardPreferences.AddRangeAsync(preferences);
            await context.SaveChangesAsync();
        }
    }
}

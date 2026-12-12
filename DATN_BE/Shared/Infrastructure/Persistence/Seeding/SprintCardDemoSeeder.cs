using DATN_BE.Modules.ProjectManagement.Domain.Entities;
using DATN_BE.Modules.ProjectManagement.Domain.Enum;
using DATN_BE.Modules.Task.Domain.Entities;
using DATN_BE.Modules.Task.Domain.Enum;

namespace DATN_BE.Shared.Infrastructure.Persistence.Seeding
{
    internal static class SprintCardDemoSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context, DemoSeedContext seed)
        {
            var now = seed.Now;
            var sprints = new List<Sprint>();
            var cards = new List<Card>();
            var snapshots = new List<SprintCardSnapshot>();
            var dependencies = new List<CardDependency>();
            var colPositions = new Dictionary<Guid, int>();

            Sprint AddSprint(
                string key,
                string projectKey,
                string boardKey,
                string name,
                string goal,
                double startDaysOffset,
                double endDaysOffset,
                SprintStatus status,
                double createdDaysAgo)
            {
                var sprint = new Sprint
                {
                    Id = Guid.NewGuid(),
                    ProjectId = seed.Project(projectKey).Id,
                    BoardId = seed.Board(boardKey).Id,
                    Name = name,
                    Goal = goal,
                    StartDate = now.AddDays(startDaysOffset),
                    EndDate = now.AddDays(endDaysOffset),
                    Status = status,
                    CreatedAt = now.AddDays(-createdDaysAgo),
                    UpdatedAt = now.AddDays(status == SprintStatus.Closed ? endDaysOffset : -1)
                };
                seed.Sprints[key] = sprint;
                sprints.Add(sprint);
                return sprint;
            }

            Card AddCard(
                string key,
                string boardKey,
                int colIndex,
                string title,
                string description,
                CardType type,
                CardPriority priority,
                int? storyPoints,
                string? assigneeKey,
                string reporterKey,
                string? sprintKey,
                double createdDaysAgo,
                double? startDaysOffset,
                double? dueDaysOffset,
                bool isCompleted,
                double? completedDaysOffset = null)
            {
                var column = seed.Col(boardKey, colIndex);
                if (!colPositions.TryGetValue(column.Id, out var pos))
                {
                    pos = 0;
                }
                colPositions[column.Id] = pos + 1;

                var createdAt = now.AddDays(-createdDaysAgo);
                DateTimeOffset? completedAt = isCompleted
                    ? now.AddDays(completedDaysOffset ?? -1)
                    : null;

                var card = new Card
                {
                    Id = Guid.NewGuid(),
                    Title = title,
                    Description = description,
                    Position = pos,
                    Type = type,
                    Priority = priority,
                    StoryPoints = storyPoints,
                    StartDate = startDaysOffset.HasValue ? now.AddDays(startDaysOffset.Value) : null,
                    DueDate = dueDaysOffset.HasValue ? now.AddDays(dueDaysOffset.Value) : null,
                    IsCompleted = isCompleted || column.IsDoneColumn,
                    CompletedAt = completedAt ?? (column.IsDoneColumn ? now.AddDays(-1) : null),
                    ColumnId = column.Id,
                    AssigneeId = assigneeKey != null ? seed.User(assigneeKey).Id : null,
                    ReporterId = seed.User(reporterKey).Id,
                    SprintId = sprintKey != null ? seed.Sprint(sprintKey).Id : null,
                    CreatedAt = createdAt,
                    UpdatedAt = completedAt ?? now.AddHours(-6)
                };

                seed.Cards[key] = card;
                cards.Add(card);
                return card;
            }

            void AddSnapshot(string sprintKey, Card card, bool wasCompleted, bool isCarriedOver, DateTimeOffset closedAt)
            {
                var sprint = seed.Sprint(sprintKey);
                var effectiveDeadline = card.DueDate ?? sprint.EndDate;
                DateTimeOffset? snapCompletedAt = wasCompleted ? (card.CompletedAt ?? closedAt) : null;
                var wasOnTime = wasCompleted && snapCompletedAt!.Value <= effectiveDeadline;

                snapshots.Add(new SprintCardSnapshot
                {
                    Id = Guid.NewGuid(),
                    SprintId = sprint.Id,
                    CardId = card.Id,
                    AssigneeId = card.AssigneeId,
                    CardTitle = card.Title,
                    Priority = card.Priority,
                    StoryPoints = card.StoryPoints,
                    DueDate = card.DueDate,
                    CompletedAt = snapCompletedAt,
                    WasCompleted = wasCompleted,
                    WasOnTime = wasOnTime,
                    IsCarriedOver = isCarriedOver,
                    CreatedAt = closedAt,
                    UpdatedAt = closedAt
                });
            }

            void AddDep(string blockedCardKey, string blockingCardKey, double daysAgo)
            {
                var ts = now.AddDays(-daysAgo);
                dependencies.Add(new CardDependency
                {
                    Id = Guid.NewGuid(),
                    BlockedCardId = seed.Card(blockedCardKey).Id,
                    BlockingCardId = seed.Card(blockingCardKey).Id,
                    CreatedAt = ts,
                    UpdatedAt = ts
                });
            }

            // =========================================================================
            // 1. SPRINTS (10 Sprints: 4 Closed, 3 Active, 3 Future)
            // =========================================================================
            var tfS1 = AddSprint("tf-s1", "tf", "tf-scrum",
                "Sprint 1: Khởi tạo Nền tảng & Xác thực",
                "Hoàn thiện đăng ký, đăng nhập JWT, Refresh Token rotation và phân quyền RBAC 3 tầng.",
                -42, -28, SprintStatus.Closed, 45);

            var tfS2 = AddSprint("tf-s2", "tf", "tf-scrum",
                "Sprint 2: Bảng Kanban, Kéo thả & Realtime",
                "Triển khai giao diện bảng Kanban CDK Drag-and-Drop, đồng bộ SignalR và bình luận thẻ.",
                -28, -14, SprintStatus.Closed, 30);

            AddSprint("tf-s3", "tf", "tf-scrum",
                "Sprint 3: Quản lý Sprint, Phụ thuộc & Báo cáo Năng suất",
                "Hoàn tất vòng đời Sprint, kiểm tra phụ thuộc vòng (Cycle Detection) và biểu đồ năng suất.",
                -10, 4, SprintStatus.Active, 14);

            AddSprint("tf-s4", "tf", "tf-scrum",
                "Sprint 4: Tối ưu Hiệu năng & Thông báo Đa kênh",
                "Tối ưu truy vấn EF Core, bổ sung cài đặt lọc nâng cao và thông báo nhắc hạn tự động.",
                5, 19, SprintStatus.Future, 7);

            var aiS1 = AddSprint("ai-s1", "ai", "ai-scrum",
                "Sprint 1: Pipeline Nạp tài liệu & pgvector",
                "Tải tài liệu dự án, tách đoạn văn bản (chunking) và lưu vector embedding vào PostgreSQL.",
                -24, -10, SprintStatus.Closed, 26);

            AddSprint("ai-s2", "ai", "ai-scrum",
                "Sprint 2: RAG Hội thoại & Text-to-SQL",
                "Xây dựng chatbot truy xuất ngữ cảnh theo Workspace và chuyển đổi câu hỏi tiến độ thành SQL.",
                -9, 5, SprintStatus.Active, 11);

            AddSprint("ai-s3", "ai", "ai-scrum",
                "Sprint 3: Gợi ý Chia nhỏ Task & Ước lượng SP",
                "Tự động đề xuất checklist công việc con và gợi ý Story Points dựa trên lịch sử dự án.",
                6, 20, SprintStatus.Future, 5);

            var mktS1 = AddSprint("mkt-s1", "mkt", "mkt-scrum",
                "Sprint 1: Thiết kế & Dựng Landing Page",
                "Hoàn thành bộ wireframe, giao diện trang chủ giới thiệu tính năng và form đăng ký dùng thử.",
                -20, -6, SprintStatus.Closed, 22);

            AddSprint("mkt-s2", "mkt", "mkt-scrum",
                "Sprint 2: Tối ưu SEO & Tích hợp Analytics",
                "Cấu hình SSR meta tags, đo lường sự kiện chuyển đổi và tối ưu điểm Core Web Vitals.",
                -5, 9, SprintStatus.Active, 7);

            AddSprint("mkt-s3", "mkt", "mkt-scrum",
                "Sprint 3: A/B Testing & Phản hồi Người dùng",
                "Chạy thử nghiệm 2 phiên bản CTA và tổng hợp khảo sát người dùng đầu tiên.",
                10, 24, SprintStatus.Future, 3);

            await context.Sprints.AddRangeAsync(sprints);

            // =========================================================================
            // 2. BOARD 1: TF — SCRUM CORE (DoneCol = 4)
            // =========================================================================

            // --- TF Sprint 1 (Closed: -42 -> -28) ---
            var tfS1ClosedAt = tfS1.EndDate;
            var s1c1 = AddCard("tf-s1-1", "tf-scrum", 4,
                "Thiết lập kiến trúc Modular Monolith & MediatR Pipeline",
                "Tổ chức các module Identity, Workspaces, ProjectManagement, Task, Security và cấu hình FluentValidation Behavior.",
                CardType.Epic, CardPriority.Urgent, 8, "minh", "lan", "tf-s1", 44, -42, -35, true, -36);
            var s1c2 = AddCard("tf-s1-2", "tf-scrum", 4,
                "Xây dựng API Đăng ký, Đăng nhập & JWT Access/Refresh Token",
                "Hỗ trợ mã hóa mật khẩu BCrypt, cấp phát JWT Bearer và cơ chế Refresh Token Rotation chống dùng lại token.",
                CardType.Features, CardPriority.Urgent, 8, "hung", "lan", "tf-s1", 43, -41, -34, true, -35);
            var s1c3 = AddCard("tf-s1-3", "tf-scrum", 4,
                "Thiết kế giao diện Đăng nhập, Đăng ký & Quên mật khẩu",
                "Dựng AuthLayout bằng Angular Standalone và Tailwind CSS v4 kèm thông báo lỗi ngx-sonner.",
                CardType.Features, CardPriority.High, 5, "thao", "lan", "tf-s1", 43, -40, -33, true, -34);
            var s1c4 = AddCard("tf-s1-4", "tf-scrum", 4,
                "Triển khai hệ thống phân quyền RBAC 3 tầng",
                "Phân tách Global Role, Workspace Role và Project Role qua IProjectAuthorizationService.",
                CardType.Features, CardPriority.Urgent, 8, "minh", "lan", "tf-s1", 42, -39, -31, true, -32);
            var s1c5 = AddCard("tf-s1-5", "tf-scrum", 4,
                "Xây dựng trang Quản trị người dùng cho SystemAdmin",
                "Hỗ trợ phân trang, tìm kiếm theo email/username, khóa và mở khóa trạng thái tài khoản.",
                CardType.Features, CardPriority.Medium, 5, "duc", "lan", "tf-s1", 41, -38, -30, true, -29); // trễ 1 ngày
            var s1c6 = AddCard("tf-s1-6", "tf-scrum", 4,
                "Tích hợp Cloudinary lưu ảnh đại diện người dùng",
                "Cấu hình ICloudinaryService, kiểm tra định dạng ảnh và ghi đè theo PublicId người dùng.",
                CardType.Task, CardPriority.Medium, 3, "hung", "lan", "tf-s1", 40, -37, -30, true, -31);
            var s1c7 = AddCard("tf-s1-7", "tf-scrum", 4,
                "Thiết kế bộ Design System & Bảng màu chuẩn cho TaskFlow",
                "Chuẩn hóa typography, spacing, trạng thái badge ưu tiên và giao diện sáng/tối trên Figma.",
                CardType.Task, CardPriority.Medium, 5, "khanh", "lan", "tf-s1", 42, -41, -33, true, -34);
            var s1c8 = AddCard("tf-s1-8", "tf-scrum", 4,
                "Viết bộ kiểm thử tự động cho luồng Auth & RBAC",
                "Xác minh 401/403 trên các endpoint bảo vệ, kiểm thử token hết hạn và tài khoản bị khóa.",
                CardType.Task, CardPriority.High, 5, "ngoc", "lan", "tf-s1", 39, -35, -29, true, -29.5);

            foreach (var c in new[] { s1c1, s1c2, s1c3, s1c4, s1c5, s1c6, s1c7, s1c8 })
            {
                AddSnapshot("tf-s1", c, wasCompleted: true, isCarriedOver: false, tfS1ClosedAt);
            }

            // --- TF Sprint 2 (Closed: -28 -> -14) — gồm 2 thẻ Carried Over từ Sprint 1! ---
            var tfS2ClosedAt = tfS2.EndDate;
            var s2c1Carry = AddCard("tf-s2-1", "tf-scrum", 4,
                "Hoàn thiện luồng Quên mật khẩu & gửi Email nền qua SMTP",
                "Chuyển từ Sprint 1: bổ sung Background Worker xử lý hàng đợi gửi email token đặt lại mật khẩu.",
                CardType.Features, CardPriority.High, 5, "duc", "lan", "tf-s2", 40, -36, -22, true, -23);
            var s2c2Carry = AddCard("tf-s2-2", "tf-scrum", 4,
                "Theo dõi lịch sử đăng nhập đa thiết bị (Security Audit)",
                "Chuyển từ Sprint 1: lưu IP, User-Agent và trạng thái đăng nhập thành công/thất bại qua MediatR Event.",
                CardType.Task, CardPriority.Medium, 3, "tuan", "lan", "tf-s2", 38, -34, -21, true, -20); // trễ 1 ngày
            // Tạo snapshot Carried Over cho 2 thẻ trên tại Sprint 1
            AddSnapshot("tf-s1", s2c1Carry, wasCompleted: false, isCarriedOver: true, tfS1ClosedAt);
            AddSnapshot("tf-s1", s2c2Carry, wasCompleted: false, isCarriedOver: true, tfS1ClosedAt);

            var s2c3 = AddCard("tf-s2-3", "tf-scrum", 4,
                "Xây dựng API & Giao diện Bảng Kanban kéo thả cột/thẻ",
                "Sử dụng @angular/cdk/drag-drop, cập nhật Position mượt mà và đồng bộ vị trí về backend.",
                CardType.Epic, CardPriority.Urgent, 8, "thao", "lan", "tf-s2", 29, -28, -18, true, -19);
            var s2c4 = AddCard("tf-s2-4", "tf-scrum", 4,
                "Triển khai SignalR BoardHub đồng bộ thao tác thời gian thực",
                "Phát sự kiện khi tạo/sửa/kéo thẻ, sắp xếp cột để mọi thành viên cùng xem bảng thấy ngay.",
                CardType.Features, CardPriority.Urgent, 8, "hung", "lan", "tf-s2", 29, -27, -17, true, -18);
            var s2c5 = AddCard("tf-s2-5", "tf-scrum", 4,
                "Xây dựng Modal Chi tiết Thẻ & Hệ thống Bình luận",
                "Cho phép sửa mô tả, ưu tiên, Story Points, gán thành viên, ảnh bìa và trao đổi bình luận.",
                CardType.Features, CardPriority.High, 8, "thao", "lan", "tf-s2", 28, -26, -16, true, -16.5);
            var s2c6 = AddCard("tf-s2-6", "tf-scrum", 4,
                "Xây dựng Hệ thống Thông báo 2 pha (PostgreSQL + SignalR)",
                "Lưu thông báo bền vững vào DB trước, sau đó đẩy realtime qua NotificationHub nếu user đang online.",
                CardType.Features, CardPriority.High, 5, "minh", "lan", "tf-s2", 27, -25, -16, true, -17);
            var s2c7 = AddCard("tf-s2-7", "tf-scrum", 4,
                "Cấu hình Soft Delete & Global Query Filter cho toàn bộ Entity",
                "Đảm bảo mọi thao tác xóa giữ lại dữ liệu kiểm toán và tạo partial unique index trên PostgreSQL.",
                CardType.Task, CardPriority.High, 5, "hung", "minh", "tf-s2", 27, -26, -19, true, -20);
            var s2c8 = AddCard("tf-s2-8", "tf-scrum", 4,
                "Sửa lỗi lệch vị trí cột khi kéo nhanh 2 lần liên tiếp",
                "Xử lý race condition giữa optimistic UI update và sự kiện SignalR trả về.",
                CardType.Bug, CardPriority.High, 3, "duc", "ngoc", "tf-s2", 22, -21, -16, true, -15); // trễ 1 ngày
            var s2c9 = AddCard("tf-s2-9", "tf-scrum", 4,
                "Kiểm thử hồi quy luồng kéo thả Kanban & đồng bộ 2 tab trình duyệt",
                "Kiểm tra kịch bản 2 người dùng kéo cùng 1 thẻ và xác minh thứ tự Position không bị trùng.",
                CardType.Task, CardPriority.Medium, 5, "ngoc", "lan", "tf-s2", 20, -19, -14.5, true, -15);

            foreach (var c in new[] { s2c1Carry, s2c2Carry, s2c3, s2c4, s2c5, s2c6, s2c7, s2c8, s2c9 })
            {
                AddSnapshot("tf-s2", c, wasCompleted: true, isCarriedOver: false, tfS2ClosedAt);
            }

            // --- TF Sprint 3 (Active: -10 -> +4) — 12 Cards rải đều 5 cột, có 1 thẻ Carried Over từ Sprint 2 ---
            var s3c1Carry = AddCard("tf-s3-1", "tf-scrum", 4,
                "Xây dựng biểu đồ Báo cáo Năng suất thành viên theo Sprint",
                "Tổng hợp tỷ lệ hoàn thành, tỷ lệ đúng hạn và điểm năng suất từ bảng SprintCardSnapshots.",
                CardType.Features, CardPriority.Urgent, 8, "minh", "lan", "tf-s3", 20, -18, -2, true, -3);
            // Ghi nhận carry-over cho s3c1Carry ở Sprint 2
            AddSnapshot("tf-s2", s3c1Carry, wasCompleted: false, isCarriedOver: true, tfS2ClosedAt);

            AddCard("tf-s3-2", "tf-scrum", 4,
                "Phát triển thuật toán BFS kiểm tra chu trình phụ thuộc thẻ",
                "Chặn người dùng tạo liên kết phụ thuộc vòng (A -> B -> C -> A) trong cùng bảng công việc.",
                CardType.Features, CardPriority.High, 5, "hung", "minh", "tf-s3", 10, -9, -3, true, -4);

            AddCard("tf-s3-3", "tf-scrum", 4,
                "Thiết kế giao diện màn hình Backlog & Lập kế hoạch Sprint",
                "Cho phép gom thẻ vào Sprint tương lai, xem tổng Story Points và bắt đầu/đóng Sprint trực quan.",
                CardType.Features, CardPriority.High, 5, "khanh", "lan", "tf-s3", 10, -9, -4, true, -5);

            // Cột 3: Kiểm thử QA (1 thẻ)
            AddCard("tf-s3-4", "tf-scrum", 3,
                "Kiểm thử API CompleteSprint và chụp dữ liệu SprintCardSnapshot",
                "Xác minh chuyển thẻ chưa hoàn thành sang Sprint mới và tính đúng WasOnTime / IsCarriedOver.",
                CardType.Task, CardPriority.High, 5, "ngoc", "lan", "tf-s3", 9, -6, 1.5, false);

            // Cột 2: Chờ duyệt Review (2 thẻ)
            AddCard("tf-s3-5", "tf-scrum", 2,
                "Tích hợp giao diện hiển thị thẻ bị chặn (IsBlocked) trên Kanban",
                "Hiển thị badge cảnh báo đỏ khi thẻ đang có phụ thuộc chưa hoàn thành và khóa kéo sang cột Done.",
                CardType.Features, CardPriority.High, 5, "thao", "lan", "tf-s3", 9, -7, 0.8, false); // sắp đến hạn trong 24h!

            AddCard("tf-s3-6", "tf-scrum", 2,
                "Hoàn thiện màn hình Lịch sử Hoạt động (Audit Log) cấp Workspace & Project",
                "Hiển thị chi tiết thay đổi trường Before/After, lọc theo hành động và phân trang mượt mà.",
                CardType.Features, CardPriority.Medium, 5, "duc", "minh", "tf-s3", 8, -6, 2, false);

            // Cột 1: Đang thực hiện (4 thẻ — có thẻ quá hạn & sắp hết hạn)
            AddCard("tf-s3-7", "tf-scrum", 1,
                "Hoàn thiện Worker nhắc hạn công việc tự động (CardDueDateReminderWorker)",
                "Quét thẻ sắp hết hạn trong 24h hoặc quá hạn dưới 7 ngày, chống gửi lặp trong 20 giờ.",
                CardType.Features, CardPriority.Urgent, 5, "hung", "lan", "tf-s3", 8, -7, -1.5, false); // QUÁ HẠN 1.5 ngày!

            AddCard("tf-s3-8", "tf-scrum", 1,
                "Thiết kế Dashboard biểu đồ năng suất nhóm & cá nhân trên Angular",
                "Hiển thị bảng xếp hạng năng suất, bộ lọc theo Board/Sprint/Khoảng ngày và phân quyền Team View.",
                CardType.Features, CardPriority.High, 8, "thao", "lan", "tf-s3", 8, -5, 3, false);

            AddCard("tf-s3-9", "tf-scrum", 1,
                "Sửa lỗi không xóa liên kết phụ thuộc khi xóa cột chứa thẻ",
                "Đảm bảo DeleteColumn dọn sạch CardComments và CardDependencies tương tự DeleteBoard.",
                CardType.Bug, CardPriority.Urgent, 3, "duc", "ngoc", "tf-s3", 5, -4, -2, false); // QUÁ HẠN 2 ngày!

            AddCard("tf-s3-10", "tf-scrum", 1,
                "Xây dựng bộ lọc tìm kiếm thẻ theo Assignee, Ưu tiên và Loại thẻ",
                "Hỗ trợ lọc đa điều kiện trực tiếp trên thanh công cụ Kanban và giữ trạng thái URL.",
                CardType.Task, CardPriority.Medium, 5, "duc", "lan", "tf-s3", 7, -4, 3.5, false);

            // Cột 0: Cần làm (2 thẻ — gồm 1 thẻ chưa gán Assignee sắp hết hạn để test Worker fallback ProjectLeader!)
            AddCard("tf-s3-11", "tf-scrum", 0,
                "Viết tài liệu hướng dẫn sử dụng API trên Scalar OpenAPI",
                "Bổ sung mô tả chi tiết cho các endpoint Sprint, Productivity và Dependency phục vụ bảo vệ đồ án.",
                CardType.Task, CardPriority.Medium, 3, null, "lan", "tf-s3", 6, -2, 0.6, false); // CHƯA GÁN + sắp đến hạn!

            AddCard("tf-s3-12", "tf-scrum", 0,
                "Kiểm tra tương thích giao diện Responsive trên màn hình Tablet",
                "Rà soát thanh cuộn ngang Kanban, modal chi tiết thẻ và bảng thành viên trên độ phân giải 768px.",
                CardType.Task, CardPriority.Low, 3, "khanh", "lan", "tf-s3", 5, null, 4, false);

            // --- TF Sprint 4 (Future: +5 -> +19) — 5 Cards ---
            AddCard("tf-s4-1", "tf-scrum", 0,
                "Hỗ trợ Export báo cáo năng suất Sprint ra file PDF/Excel",
                "Cho phép Project Leader xuất báo cáo tổng kết cuối Sprint phục vụ họp tổng kết tuần.",
                CardType.Features, CardPriority.Medium, 5, "thao", "lan", "tf-s4", 6, 5, 14, false);
            AddCard("tf-s4-2", "tf-scrum", 0,
                "Tối ưu truy vấn N+1 và bổ sung Index tổng hợp cho PostgreSQL",
                "Phân tích EXPLAIN ANALYZE trên GetBoardDetail, GetProjectBacklog và GetProjectProductivity.",
                CardType.Task, CardPriority.High, 5, "hung", "minh", "tf-s4", 6, 6, 15, false);
            AddCard("tf-s4-3", "tf-scrum", 0,
                "Bổ sung tính năng @mention thành viên trong bình luận thẻ",
                "Gợi ý danh sách thành viên dự án khi gõ @ và bắn thông báo CommentMention realtime.",
                CardType.Features, CardPriority.High, 8, "duc", "lan", "tf-s4", 5, 7, 17, false);
            AddCard("tf-s4-4", "tf-scrum", 0,
                "Cấu hình giới hạn tỷ lệ gọi API (Rate Limiting) cho luồng Auth",
                "Bảo vệ endpoint đăng nhập và quên mật khẩu trước tấn công brute-force.",
                CardType.Task, CardPriority.High, 3, "tuan", "minh", "tf-s4", 5, 8, 16, false);
            AddCard("tf-s4-5", "tf-scrum", 0,
                "Viết bộ E2E Test cho quy trình tạo dự án -> chạy Sprint -> đóng Sprint",
                "Tự động hóa kịch bản kiểm thử toàn trình đảm bảo không lỗi hồi quy trước ngày bảo vệ.",
                CardType.Task, CardPriority.Medium, 5, "ngoc", "lan", "tf-s4", 4, 10, 19, false);

            // --- TF Backlog (SprintId = null) — 7 Cards ---
            AddCard("tf-bl-1", "tf-scrum", 0,
                "Xây dựng chế độ xem Lịch (Calendar View) theo hạn chót thẻ",
                "Hiển thị trực quan các thẻ công việc theo tuần/tháng dựa trên StartDate và DueDate.",
                CardType.Epic, CardPriority.Medium, 13, null, "lan", null, 15, null, null, false);
            AddCard("tf-bl-2", "tf-scrum", 0,
                "Cho phép đính kèm tệp tài liệu (PDF, DOCX) vào thẻ công việc",
                "Tải tệp đính kèm lên lưu trữ đám mây và hiển thị danh sách xem trước trong Card Modal.",
                CardType.Features, CardPriority.Medium, 8, null, "lan", null, 14, null, null, false);
            AddCard("tf-bl-3", "tf-scrum", 0,
                "Thêm tính năng Nhân bản (Duplicate) thẻ và mẫu thẻ chuẩn",
                "Tiết kiệm thời gian tạo các đầu việc lặp lại theo chu kỳ Sprint.",
                CardType.Features, CardPriority.Low, 3, "thao", "lan", null, 12, null, null, false);
            AddCard("tf-bl-4", "tf-scrum", 0,
                "Hỗ trợ phím tắt thao tác nhanh trên bảng Kanban",
                "Nhấn phím N để tạo thẻ mới, F để mở bộ lọc, Esc để đóng modal chi tiết.",
                CardType.Task, CardPriority.Low, 3, "khanh", "thao", null, 11, null, null, false);
            AddCard("tf-bl-5", "tf-scrum", 0,
                "Xây dựng màn hình Thùng rác khôi phục thẻ đã xóa mềm",
                "Cho phép Project Leader xem danh sách thẻ IsDeleted = true và khôi phục lại cột cũ.",
                CardType.Features, CardPriority.Medium, 5, "duc", "minh", null, 10, null, null, false);
            AddCard("tf-bl-6", "tf-scrum", 0,
                "Sửa lỗi thanh cuộn ngang không mượt trên Safari macOS",
                "Điều chỉnh CSS overscroll-behavior và container flex trên bảng nhiều hơn 6 cột.",
                CardType.Bug, CardPriority.Low, 2, null, "ngoc", null, 8, null, null, false);
            AddCard("tf-bl-7", "tf-scrum", 0,
                "Tích hợp Webhook thông báo thay đổi trạng thái sang Slack/Discord",
                "Cho phép Workspace Owner cấu hình Webhook URL nhận thông báo khi Sprint bắt đầu/kết thúc.",
                CardType.Features, CardPriority.Low, 8, null, "minh", null, 6, null, null, false);

            // =========================================================================
            // 3. BOARD 2: TF — KANBAN VẬN HÀNH & SỬA LỖI (10 Cards — DoneCol = 3)
            // =========================================================================
            AddCard("tf-kb-1", "tf-kanban", 3,
                "Khắc phục lỗi 500 khi tải ảnh đại diện lớn hơn 5MB",
                "Bổ sung FluentValidation kiểm tra kích thước tối đa và trả về thông báo HTTP 400 rõ ràng.",
                CardType.Bug, CardPriority.High, 2, "hung", "ngoc", null, 24, -23, -20, true, -21);
            AddCard("tf-kb-2", "tf-kanban", 3,
                "Sửa lỗi mất kết nối SignalR khi Access Token hết hạn sau 5 phút",
                "Cấu hình tự động làm mới token trước khi reconnect Hub trên frontend Angular.",
                CardType.Bug, CardPriority.Urgent, 5, "thao", "minh", null, 20, -19, -15, true, -16);
            AddCard("tf-kb-3", "tf-kanban", 3,
                "Cập nhật chỉ mục Unique Index theo bộ lọc mềm cho Workspace.Slug",
                "Cho phép tạo lại Workspace trùng slug với Workspace đã bị xóa mềm trước đó.",
                CardType.Task, CardPriority.Medium, 3, "hung", "minh", null, 18, -17, -14, true, -13); // trễ 1 ngày
            AddCard("tf-kb-4", "tf-kanban", 3,
                "Sửa lỗi hiển thị múi giờ UTC thay vì GMT+7 trên thẻ DueDate",
                "Chuẩn hóa pipe hiển thị ngày giờ sang Asia/Ho_Chi_Minh thống nhất toàn ứng dụng.",
                CardType.Bug, CardPriority.Medium, 2, "duc", "ngoc", null, 14, -13, -10, true, -11);
            AddCard("tf-kb-5", "tf-kanban", 3,
                "Bổ sung hộp thoại xác nhận tác động khi gỡ thành viên khỏi Workspace",
                "Hiển thị số lượng dự án và thẻ công việc đang được gán cho thành viên trước khi gỡ.",
                CardType.Features, CardPriority.High, 3, "thao", "lan", null, 12, -11, -7, true, -8);
            AddCard("tf-kb-6", "tf-kanban", 2,
                "Xử lý lỗi không cập nhật số đếm bình luận ngay sau khi thêm comment",
                "Đồng bộ CommentsCount trong SignalR store của Board ngay khi modal đóng.",
                CardType.Bug, CardPriority.Medium, 2, "duc", "ngoc", null, 6, -5, 1.2, false);
            AddCard("tf-kb-7", "tf-kanban", 1,
                "Khắc phục lỗi chậm tải danh sách người dùng khi tìm kiếm tiếng Việt có dấu",
                "Kiểm tra collation PostgreSQL và tối ưu truy vấn ILIKE/ToLower trên bảng Users.",
                CardType.Bug, CardPriority.Urgent, 5, "hung", "minh", null, 5, -4, -1, false); // QUÁ HẠN 1 ngày
            AddCard("tf-kb-8", "tf-kanban", 1,
                "Sửa lỗi giao diện dropdown chọn người thực hiện bị che bởi khung Modal",
                "Chuyển menu dropdown sang CDK Overlay Portal để hiển thị nổi trên cùng.",
                CardType.Bug, CardPriority.High, 3, "thao", "khanh", null, 4, -3, 0.7, false); // sắp đến hạn < 24h
            AddCard("tf-kb-9", "tf-kanban", 0,
                "Kiểm tra rò rỉ bộ nhớ Subscription RxJS trên trang chi tiết Board",
                "Thay thế toàn bộ manual subscribe bằng takeUntilDestroyed() của Angular.",
                CardType.Task, CardPriority.Medium, 3, "thao", "minh", null, 3, null, 5, false);
            AddCard("tf-kb-10", "tf-kanban", 0,
                "Bổ sung cảnh báo trình duyệt khi đóng tab lúc đang nhập dở mô tả thẻ",
                "Ngăn người dùng vô tình mất nội dung mô tả dài chưa bấm Lưu.",
                CardType.Task, CardPriority.Low, 2, "khanh", "lan", null, 2, null, 7, false);

            // =========================================================================
            // 4. BOARD 3: AI — SCRUM AI ENGINE & RAG (DoneCol = 3)
            // =========================================================================
            var aiS1ClosedAt = aiS1.EndDate;
            var aiS1c1 = AddCard("ai-s1-1", "ai-scrum", 3,
                "Cài đặt extension pgvector và thiết kế bảng AI_KnowledgeDocs, AI_DocChunks",
                "Khởi tạo cột vector(1536) và chỉ mục HNSW trên PostgreSQL phục vụ tìm kiếm tương đồng ngữ nghĩa.",
                CardType.Epic, CardPriority.Urgent, 8, "mai", "hung", "ai-s1", 25, -24, -17, true, -18);
            var aiS1c2 = AddCard("ai-s1-2", "ai-scrum", 3,
                "Xây dựng dịch vụ trích xuất văn bản PDF/Markdown và chia đoạn Chunk",
                "Áp dụng chiến lược chunk 500 token kèm overlap 80 token giữ nguyên ngữ cảnh đoạn văn.",
                CardType.Features, CardPriority.High, 5, "mai", "hung", "ai-s1", 24, -22, -15, true, -16);
            var aiS1c3 = AddCard("ai-s1-3", "ai-scrum", 3,
                "Tích hợp Semantic Kernel gọi API Embedding & lưu Vector theo ProjectId",
                "Gắn chặt WorkspaceId và ProjectId vào metadata của từng chunk để cô lập dữ liệu đa thuê bao.",
                CardType.Features, CardPriority.Urgent, 8, "hung", "hung", "ai-s1", 23, -21, -13, true, -14);
            var aiS1c4 = AddCard("ai-s1-4", "ai-scrum", 3,
                "Xây dựng giao diện quản lý Kho tài liệu AI cho từng dự án",
                "Cho phép tải lên tài liệu đặc tả, xem trạng thái đã lập chỉ mục và xóa tài liệu cũ.",
                CardType.Features, CardPriority.Medium, 5, "thao", "hung", "ai-s1", 22, -19, -12, true, -11); // trễ 1 ngày
            var aiS1c5 = AddCard("ai-s1-5", "ai-scrum", 3,
                "Kiểm thử cô lập tìm kiếm Vector giữa 2 Workspace khác nhau",
                "Xác minh truy vấn RAG của người dùng Workspace A tuyệt đối không lộ chunk của Workspace B.",
                CardType.Task, CardPriority.Urgent, 5, "ngoc", "hung", "ai-s1", 18, -16, -10.5, true, -11);
            var aiS1c6 = AddCard("ai-s1-6", "ai-scrum", 3,
                "Cấu hình biến môi trường bảo mật cho OpenAI API Key",
                "Tách khóa LLM ra khỏi mã nguồn, dùng User Secrets ở dev và biến môi trường khi triển khai.",
                CardType.Task, CardPriority.High, 2, "duc", "hung", "ai-s1", 21, -20, -14, true, -15);

            foreach (var c in new[] { aiS1c1, aiS1c2, aiS1c3, aiS1c4, aiS1c5, aiS1c6 })
            {
                AddSnapshot("ai-s1", c, wasCompleted: true, isCarriedOver: false, aiS1ClosedAt);
            }

            // --- AI Sprint 2 (Active: -9 -> +5) — 8 Cards (1 thẻ carry-over từ AI Sprint 1) ---
            var aiS2c1Carry = AddCard("ai-s2-1", "ai-scrum", 3,
                "Thiết kế bảng AI_Conversations, AI_Messages & lưu lịch sử hội thoại",
                "Chuyển từ Sprint 1: lưu đầy đủ câu hỏi, nguồn trích dẫn RAG và câu SQL sinh ra.",
                CardType.Features, CardPriority.High, 5, "duc", "hung", "ai-s2", 18, -15, -3, true, -4);
            AddSnapshot("ai-s1", aiS2c1Carry, wasCompleted: false, isCarriedOver: true, aiS1ClosedAt);

            AddCard("ai-s2-2", "ai-scrum", 3,
                "Xây dựng từ điển lược đồ AI_SchemaDictionaries cho Text-to-SQL",
                "Mô tả rõ ý nghĩa các bảng Cards, Sprints, ProjectMembers giúp LLM sinh câu truy vấn chính xác.",
                CardType.Task, CardPriority.High, 5, "mai", "hung", "ai-s2", 9, -8, -2, true, -3);
            AddCard("ai-s2-3", "ai-scrum", 2,
                "Triển khai bộ kiểm duyệt SQL chỉ cho phép câu lệnh SELECT an toàn",
                "Chặn tuyệt đối INSERT/UPDATE/DELETE/DROP và tự động tiêm điều kiện lọc theo ProjectId được cấp quyền.",
                CardType.Features, CardPriority.Urgent, 8, "hung", "hung", "ai-s2", 9, -7, 1, false);
            AddCard("ai-s2-4", "ai-scrum", 1,
                "Tối ưu Prompt RAG tiếng Việt có trích dẫn nguồn tài liệu",
                "Yêu cầu trợ lý AI trả lời bám sát ngữ cảnh, ghi rõ tên tài liệu tham khảo và từ chối bịa thông tin.",
                CardType.Features, CardPriority.High, 5, "mai", "hung", "ai-s2", 8, -6, 2, false);
            AddCard("ai-s2-5", "ai-scrum", 1,
                "Xây dựng khung Chat Trợ lý AI dạng Drawer trượt cạnh màn hình",
                "Hỗ trợ hiển thị Markdown, bảng kết quả SQL và nút tạo nhanh thẻ công việc từ gợi ý của AI.",
                CardType.Features, CardPriority.High, 8, "thao", "hung", "ai-s2", 8, -5, 3, false);
            AddCard("ai-s2-6", "ai-scrum", 1,
                "Sửa lỗi timeout khi gửi câu hỏi Text-to-SQL phức tạp nhiều JOIN",
                "Đặt CommandTimeout 15 giây và tối ưu prompt rút gọn danh sách cột cần SELECT.",
                CardType.Bug, CardPriority.High, 3, "duc", "ngoc", "ai-s2", 4, -3, -0.5, false); // QUÁ HẠN nhẹ
            AddCard("ai-s2-7", "ai-scrum", 0,
                "Đánh giá độ chính xác bộ 30 câu hỏi mẫu tiếng Việt cho RAG & Text-to-SQL",
                "Đo tỷ lệ sinh SQL chạy đúng và tỷ lệ trích dẫn đúng đoạn tài liệu trên dữ liệu dự án mẫu.",
                CardType.Task, CardPriority.High, 5, "ngoc", "hung", "ai-s2", 5, -1, 4, false);
            AddCard("ai-s2-8", "ai-scrum", 0,
                "Bổ sung cơ chế streaming câu trả lời AI theo từng token (SSE)",
                "Cải thiện cảm nhận tốc độ phản hồi khi trợ lý AI viết câu trả lời dài.",
                CardType.Features, CardPriority.Medium, 5, "hung", "mai", "ai-s2", 4, null, 5, false);

            // --- AI Sprint 3 (Future) — 3 Cards ---
            AddCard("ai-s3-1", "ai-scrum", 0,
                "Xây dựng tính năng AI tự động chia nhỏ Epic thành các Task con",
                "Nhận mô tả tính năng lớn và trả về danh sách 4-8 task kèm tiêu chí nghiệm thu.",
                CardType.Features, CardPriority.High, 8, "mai", "hung", "ai-s3", 4, 6, 15, false);
            AddCard("ai-s3-2", "ai-scrum", 0,
                "Gợi ý Story Points dựa trên lịch sử các thẻ tương tự đã hoàn thành",
                "So khớp vector mô tả thẻ mới với các thẻ cũ trong dự án để đề xuất điểm Fibonacci.",
                CardType.Features, CardPriority.Medium, 5, "mai", "hung", "ai-s3", 3, 8, 17, false);
            AddCard("ai-s3-3", "ai-scrum", 0,
                "Thêm nút 'Tạo hàng loạt thẻ vào Backlog' từ kết quả phân rã AI",
                "Cho phép PM chỉnh sửa lại tiêu đề/điểm trước khi lưu đồng loạt xuống cơ sở dữ liệu.",
                CardType.Task, CardPriority.Medium, 5, "thao", "hung", "ai-s3", 3, 10, 19, false);

            // --- AI Backlog (SprintId = null) — 4 Cards ---
            AddCard("ai-bl-1", "ai-scrum", 0,
                "Tóm tắt tự động tiến độ cuối ngày (Daily Standup Summary)",
                "Tổng hợp các thẻ vừa hoàn thành, thẻ đang bị chặn và thẻ sắp quá hạn bằng AI.",
                CardType.Features, CardPriority.Medium, 8, null, "hung", null, 10, null, null, false);
            AddCard("ai-bl-2", "ai-scrum", 0,
                "Hỗ trợ đọc nội dung file DOCX và bảng tính CSV vào kho tri thức",
                "Mở rộng pipeline nạp tài liệu ngoài định dạng PDF và Markdown.",
                CardType.Task, CardPriority.Low, 5, null, "mai", null, 9, null, null, false);
            AddCard("ai-bl-3", "ai-scrum", 0,
                "Theo dõi chi phí token LLM theo từng Workspace",
                "Ghi nhận prompt_tokens và completion_tokens vào bảng AI_Messages để thống kê sử dụng.",
                CardType.Task, CardPriority.Medium, 3, "duc", "hung", null, 7, null, null, false);
            AddCard("ai-bl-4", "ai-scrum", 0,
                "Cảnh báo phát hiện thẻ trùng lặp khi người dùng tạo task mới",
                "So sánh độ tương đồng tiêu đề thẻ mới với các thẻ đang mở trên cùng Board.",
                CardType.Features, CardPriority.Low, 5, null, "mai", null, 5, null, null, false);

            // =========================================================================
            // 5. BOARD 4: OPS — KANBAN DEVOPS & CI/CD (7 Cards — DoneCol = 3)
            // =========================================================================
            AddCard("ops-1", "ops-kanban", 3,
                "Viết Dockerfile multi-stage tối ưu cho Backend .NET và Frontend Angular",
                "Giảm dung lượng image production xuống dưới 250MB và cấu hình healthcheck.",
                CardType.Task, CardPriority.High, 5, "tuan", "minh", null, 25, -24, -18, true, -19);
            AddCard("ops-2", "ops-kanban", 3,
                "Cấu hình Docker Compose tích hợp PostgreSQL pgvector cho môi trường Dev",
                "Khởi chạy nhanh toàn bộ stack bằng 1 lệnh duy nhất kèm volume lưu trữ dữ liệu.",
                CardType.Task, CardPriority.High, 3, "tuan", "minh", null, 22, -21, -16, true, -17);
            AddCard("ops-3", "ops-kanban", 3,
                "Thiết lập GitHub Actions tự động chạy dotnet build & dotnet test khi mở PR",
                "Chặn merge mã nguồn khi build lỗi hoặc có unit test thất bại.",
                CardType.Features, CardPriority.Medium, 5, "hung", "tuan", null, 18, -17, -11, true, -12);
            AddCard("ops-4", "ops-kanban", 2,
                "Thiết lập cấu trúc ghi log tập trung (Structured Logging) với Serilog",
                "Ghi nhận RequestId, UserId và thời gian xử lý API để dễ truy vết sự cố.",
                CardType.Task, CardPriority.Medium, 3, "tuan", "minh", null, 10, -8, 2, false);
            AddCard("ops-5", "ops-kanban", 1,
                "Cấu hình sao lưu tự động PostgreSQL hàng đêm (pg_dump cron)",
                "Lưu bản sao lưu nén 7 ngày gần nhất và kiểm thử quy trình khôi phục dữ liệu.",
                CardType.Task, CardPriority.High, 5, "tuan", "minh", null, 8, -6, 1.5, false);
            AddCard("ops-6", "ops-kanban", 1,
                "Kiểm tra cấu hình CORS & bảo mật Cookie HttpOnly trên môi trường HTTPS",
                "Đảm bảo SameSite=None, Secure=true hoạt động ổn định giữa Angular và ASP.NET Core.",
                CardType.Bug, CardPriority.High, 3, "nam", "tuan", null, 5, -3, 0.9, false);
            AddCard("ops-7", "ops-kanban", 0,
                "Xây dựng trang giám sát tình trạng kết nối DB và Background Workers",
                "Tích hợp ASP.NET Core HealthChecks endpoint cho hệ thống giám sát.",
                CardType.Task, CardPriority.Low, 3, "tuan", "minh", null, 3, null, 8, false);

            // =========================================================================
            // 6. WORKSPACE 2 (NOVA): MKT KANBAN (7 Cards — DoneCol = 3) & MKT SCRUM (DoneCol = 3)
            // =========================================================================
            AddCard("mkt-kb-1", "mkt-kanban", 3,
                "Xây dựng bộ thông điệp định vị sản phẩm TaskFlow AI",
                "Chốt slogan, 3 lợi ích cốt lõi và tài liệu hướng dẫn giọng văn truyền thông.",
                CardType.Task, CardPriority.High, 5, "huong", "quang", null, 23, -22, -16, true, -17);
            AddCard("mkt-kb-2", "mkt-kanban", 3,
                "Thiết kế bộ ấn phẩm Social Media & Banner giới thiệu tính năng Kanban",
                "Hoàn thiện 12 mẫu ảnh tỉ lệ 1:1 và 16:9 đồng bộ màu thương hiệu.",
                CardType.Features, CardPriority.Medium, 5, "khanh", "quang", null, 19, -18, -12, true, -13);
            AddCard("mkt-kb-3", "mkt-kanban", 3,
                "Viết chuỗi 5 bài blog chia sẻ quản trị dự án Agile/Scrum cho nhóm nhỏ",
                "Chuẩn hóa từ khóa SEO và chèn hình ảnh minh họa giao diện sản phẩm.",
                CardType.Task, CardPriority.Medium, 5, "quang", "huong", null, 16, -15, -9, true, -8); // trễ 1 ngày
            AddCard("mkt-kb-4", "mkt-kanban", 2,
                "Duyệt kịch bản video Demo 2 phút giới thiệu Trợ lý AI",
                "Tập trung trình diễn cảnh RAG hỏi đáp tài liệu và tự động chia nhỏ task.",
                CardType.Task, CardPriority.High, 3, "huong", "quang", null, 7, -6, 1.5, false);
            AddCard("mkt-kb-5", "mkt-kanban", 1,
                "Quay và dựng video giới thiệu sản phẩm cho ngày ra mắt",
                "Ghi hình thao tác thực tế độ phân giải 1080p, lồng phụ đề tiếng Việt và nhạc nền.",
                CardType.Features, CardPriority.Urgent, 8, "khanh", "quang", null, 6, -4, 3, false);
            AddCard("mkt-kb-6", "mkt-kanban", 1,
                "Chuẩn bị bộ Email Onboarding chào mừng người dùng đăng ký mới",
                "Thiết kế 3 email tự động hướng dẫn tạo Workspace, Project và Sprint đầu tiên.",
                CardType.Task, CardPriority.Medium, 3, "quang", "huong", null, 5, -3, 2, false);
            AddCard("mkt-kb-7", "mkt-kanban", 0,
                "Lập kế hoạch chạy quảng cáo thử nghiệm trên Facebook & LinkedIn",
                "Xác định tệp đối tượng Tech Lead/PM, ngân sách và chỉ số CPL mục tiêu.",
                CardType.Task, CardPriority.Medium, 3, "quang", "huong", null, 3, null, 6, false);

            // --- MKT Sprint 1 (Closed: -20 -> -6) ---
            var mktS1ClosedAt = mktS1.EndDate;
            var ms1c1 = AddCard("mkt-s1-1", "mkt-scrum", 3,
                "Thiết kế Wireframe & UI hoàn chỉnh cho Landing Page TaskFlow",
                "Bao gồm Hero section, bảng so sánh tính năng, biểu đồ năng suất và CTA đăng ký.",
                CardType.Features, CardPriority.High, 5, "khanh", "quang", "mkt-s1", 21, -20, -14, true, -15);
            var ms1c2 = AddCard("mkt-s1-2", "mkt-scrum", 3,
                "Lập trình giao diện Landing Page chuẩn Responsive bằng Angular & Tailwind",
                "Đảm bảo hiển thị sắc nét trên Desktop, Tablet và Mobile, hỗ trợ SSR.",
                CardType.Features, CardPriority.Urgent, 8, "nam", "quang", "mkt-s1", 20, -18, -9, true, -10);
            var ms1c3 = AddCard("mkt-s1-3", "mkt-scrum", 3,
                "Xây dựng Form đăng ký dùng thử và kết nối API lưu lead",
                "Kiểm tra định dạng email, hiển thị trạng thái gửi thành công và gửi email xác nhận.",
                CardType.Task, CardPriority.High, 3, "nam", "quang", "mkt-s1", 16, -14, -8, true, -9);
            var ms1c4 = AddCard("mkt-s1-4", "mkt-scrum", 3,
                "Hoàn thiện nội dung trang Bảng giá & Câu hỏi thường gặp (FAQ)",
                "Trình bày rõ 3 gói sử dụng: Miễn phí, Nhóm chuyên nghiệp và Doanh nghiệp.",
                CardType.Task, CardPriority.Medium, 3, "quang", "huong", "mkt-s1", 15, -13, -8, true, -7); // trễ 1 ngày
            var ms1c5 = AddCard("mkt-s1-5", "mkt-scrum", 3,
                "Rà soát hình ảnh, font chữ và hiệu ứng chuyển động trước khi xuất bản",
                "Kiểm tra chéo trên Chrome, Safari và Edge theo bản thiết kế gốc.",
                CardType.Task, CardPriority.Medium, 2, "huong", "quang", "mkt-s1", 12, -10, -6.5, true, -7);

            foreach (var c in new[] { ms1c1, ms1c2, ms1c3, ms1c4, ms1c5 })
            {
                AddSnapshot("mkt-s1", c, wasCompleted: true, isCarriedOver: false, mktS1ClosedAt);
            }

            // --- MKT Sprint 2 (Active: -5 -> +9) — 5 Cards ---
            AddCard("mkt-s2-1", "mkt-scrum", 3,
                "Cấu hình OpenGraph, Meta Description và Sitemap XML cho SEO",
                "Đảm bảo chia sẻ link lên mạng xã hội hiển thị đúng ảnh xem trước và mô tả.",
                CardType.Task, CardPriority.High, 3, "nam", "quang", "mkt-s2", 5, -5, -1, true, -2);
            AddCard("mkt-s2-2", "mkt-scrum", 2,
                "Tích hợp Google Analytics 4 đo lường tỷ lệ bấm nút Đăng ký",
                "Gắn sự kiện custom event cho CTA đầu trang, bảng giá và form cuối trang.",
                CardType.Features, CardPriority.High, 3, "nam", "quang", "mkt-s2", 5, -4, 2, false);
            AddCard("mkt-s2-3", "mkt-scrum", 1,
                "Tối ưu kích thước ảnh WebP và điểm Lighthouse Performance > 95",
                "Nén toàn bộ ảnh minh họa, bật lazy-loading và preload font chính.",
                CardType.Task, CardPriority.Medium, 5, "nam", "quang", "mkt-s2", 4, -3, 4, false);
            AddCard("mkt-s2-4", "mkt-scrum", 1,
                "Thiết kế khu vực Trưng bày phản hồi khách hàng (Testimonials)",
                "Bổ sung slider nhận xét của các nhóm thử nghiệm sản phẩm.",
                CardType.Features, CardPriority.Medium, 3, "khanh", "huong", "mkt-s2", 4, -2, 5, false);
            AddCard("mkt-s2-5", "mkt-scrum", 0,
                "Kiểm tra tốc độ tải trang từ mạng di động 4G",
                "Đo thời gian LCP, CLS và xử lý các tài nguyên gây chặn hiển thị.",
                CardType.Task, CardPriority.Low, 2, "quang", "huong", "mkt-s2", 3, null, 7, false);

            // --- MKT Backlog — 3 Cards ---
            AddCard("mkt-bl-1", "mkt-scrum", 0,
                "Xây dựng trang Tài liệu hướng dẫn nhanh (Quick Start Guide)",
                "Hướng dẫn từng bước bằng hình ảnh cho người dùng lần đầu trải nghiệm.",
                CardType.Features, CardPriority.Medium, 5, null, "quang", null, 8, null, null, false);
            AddCard("mkt-bl-2", "mkt-scrum", 0,
                "Thêm tính năng chuyển đổi ngôn ngữ Anh/Việt trên Landing Page",
                "Phục vụ khách hàng doanh nghiệp quốc tế.",
                CardType.Features, CardPriority.Low, 8, null, "huong", null, 6, null, null, false);
            AddCard("mkt-bl-3", "mkt-scrum", 0,
                "Tích hợp hộp chat hỗ trợ trực tuyến ở góc dưới màn hình",
                "Giải đáp thắc mắc cho khách tham quan trang bảng giá.",
                CardType.Task, CardPriority.Low, 3, "nam", "quang", null, 4, null, null, false);

            // =========================================================================
            // 7. WORKSPACE 3 (DATN): KANBAN KHÓA LUẬN (6 Cards — DoneCol = 3)
            // =========================================================================
            AddCard("datn-1", "datn-kanban", 3,
                "Hoàn thiện Chương 1: Tổng quan đề tài & Khảo sát hệ thống hiện có",
                "So sánh ưu nhược điểm của Trello, Jira, Asana và nêu rõ bài toán tích hợp AI.",
                CardType.Task, CardPriority.High, 5, "vy", "vy", null, 23, -22, -14, true, -15);
            AddCard("datn-2", "datn-kanban", 3,
                "Vẽ sơ đồ ERD, Use Case và Kiến trúc Modular Monolith + CQRS",
                "Chuẩn hóa sơ đồ 20 bảng dữ liệu PostgreSQL và luồng phân quyền RBAC 3 tầng.",
                CardType.Task, CardPriority.High, 5, "minh", "vy", null, 19, -18, -10, true, -11);
            AddCard("datn-3", "datn-kanban", 2,
                "Hoàn thiện Chương 3: Thiết kế mô-đun Trợ lý AI (RAG & Text-to-SQL)",
                "Trình bày cơ chế vector embedding pgvector, cô lập đa thuê bao và kiểm duyệt SQL an toàn.",
                CardType.Features, CardPriority.Urgent, 8, "mai", "vy", null, 12, -10, 2, false);
            AddCard("datn-4", "datn-kanban", 1,
                "Xây dựng bộ kịch bản Demo trực tiếp trước Hội đồng Bảo vệ",
                "Kịch bản 15 phút đi qua RBAC, Kanban realtime, Sprint/Productivity, Dependency và AI.",
                CardType.Task, CardPriority.Urgent, 5, "duc", "vy", null, 8, -5, 3, false);
            AddCard("datn-5", "datn-kanban", 1,
                "Thiết kế bộ Slide thuyết trình bảo vệ Đồ án Tốt nghiệp",
                "Tối đa 25 slide súc tích, nhiều biểu đồ kiến trúc và số liệu kiểm thử thực tế.",
                CardType.Task, CardPriority.High, 5, "vy", "vy", null, 6, -3, 5, false);
            AddCard("datn-6", "datn-kanban", 0,
                "Tổng hợp phụ lục kết quả kiểm thử Unit Test & Hiệu năng API",
                "Chụp bảng kết quả kiểm thử tự động và thời gian phản hồi trung bình của các endpoint chính.",
                CardType.Task, CardPriority.Medium, 3, "minh", "vy", null, 4, null, 7, false);

            await context.Cards.AddRangeAsync(cards);
            await context.SprintCardSnapshots.AddRangeAsync(snapshots);

            // =========================================================================
            // 8. CARD DEPENDENCIES (14 liên kết — cùng Board, cùng Sprint cho Scrum, KHÔNG chu trình)
            // =========================================================================
            // Chuỗi 3 bước trên TF Sprint 3 (Active): tf-s3-2 (Done) -> tf-s3-5 (Review) -> tf-s3-4 (QA)
            // -> Test cả blocker ĐÃ XONG (tf-s3-2) lẫn blocker CHƯA XONG (tf-s3-5 chặn tf-s3-4) và Cycle Detection!
            AddDep("tf-s3-5", "tf-s3-2", 8);   // tf-s3-5 bị chặn bởi tf-s3-2 (đã xong -> IsBlocked = false)
            AddDep("tf-s3-4", "tf-s3-5", 6);   // tf-s3-4 bị chặn bởi tf-s3-5 (chưa xong -> IsBlocked = true!)
            AddDep("tf-s3-8", "tf-s3-1", 7);   // Dashboard năng suất FE phụ thuộc API năng suất BE (đã xong)
            AddDep("tf-s3-8", "tf-s3-3", 7);   // Dashboard cũng phụ thuộc thiết kế UI (đã xong)
            AddDep("tf-s3-4", "tf-s3-9", 4);   // QA CompleteSprint bị chặn bởi bug DeleteColumn chưa xong (IsBlocked = true!)
            AddDep("tf-s3-11", "tf-s3-7", 3);  // Tài liệu API bị chặn bởi Worker nhắc hạn chưa xong
            AddDep("tf-s3-12", "tf-s3-8", 3);  // Responsive tablet bị chặn bởi Dashboard năng suất chưa xong

            // Phụ thuộc trên TF Backlog (cùng Board, cùng SprintId = null)
            AddDep("tf-bl-5", "tf-bl-3", 5);

            // Phụ thuộc trên TF Kanban (Board 2)
            AddDep("tf-kb-6", "tf-kb-2", 6);   // Blocker đã xong
            AddDep("tf-kb-9", "tf-kb-8", 3);   // Blocker chưa xong -> IsBlocked = true

            // Phụ thuộc trên AI Sprint 2 (Active)
            AddDep("ai-s2-5", "ai-s2-3", 6);   // Khung Chat AI bị chặn bởi bộ kiểm duyệt SQL chưa xong
            AddDep("ai-s2-7", "ai-s2-4", 4);   // Đánh giá 30 câu hỏi bị chặn bởi tối ưu Prompt RAG chưa xong
            AddDep("ai-s2-8", "ai-s2-5", 3);   // Streaming SSE bị chặn bởi khung Chat AI (chuỗi 3 bước!)

            // Phụ thuộc trên MKT Sprint 2 (Active)
            AddDep("mkt-s2-5", "mkt-s2-3", 2); // Kiểm tra 4G bị chặn bởi tối ưu WebP/Lighthouse

            await context.CardDependencies.AddRangeAsync(dependencies);
            await context.SaveChangesAsync();
        }
    }
}

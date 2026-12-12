using System.Text.Json;
using DATN_BE.Modules.Notifications.Domain.Entities;
using DATN_BE.Modules.Notifications.Domain.Enum;
using DATN_BE.Modules.Security.Domain.Entities;
using DATN_BE.Modules.Security.Domain.Enum;
using DATN_BE.Modules.Task.Domain.Entities;
using DATN_BE.Shared.Enum;

namespace DATN_BE.Shared.Infrastructure.Persistence.Seeding
{
    internal static class CollaborationDemoSeeder
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DictionaryKeyPolicy = JsonNamingPolicy.CamelCase
        };

        public static async Task SeedAsync(ApplicationDbContext context, DemoSeedContext seed)
        {
            var now = seed.Now;

            // =========================================================================
            // 1. CARD COMMENTS (~52 bình luận hội thoại tự nhiên tiếng Việt)
            // =========================================================================
            var commentSpecs = new (string CardKey, string UserKey, string Text, double HoursAgo)[]
            {
                // TF Sprint 3 — Active
                ("tf-s3-1", "minh",  "Đã chốt xong công thức tính điểm năng suất: 70% tỷ lệ hoàn thành theo trọng số + 30% tỷ lệ đúng hạn.", 96),
                ("tf-s3-1", "lan",   "Quá chuẩn anh ơi, khi xem Sprint đã đóng thì đọc thẳng từ SprintCardSnapshots luôn đúng không ạ?", 92),
                ("tf-s3-1", "minh",  "Đúng rồi em, đã tách sạch nhánh Snapshot và Live để số liệu lịch sử không bao giờ bị biến động.", 88),

                ("tf-s3-2", "hung",  "Mình đã dùng BFS duyệt đồ thị có hướng trong phạm vi Board để phát hiện chu trình phụ thuộc vòng.", 110),
                ("tf-s3-2", "ngoc",  "Đã test thử chuỗi A -> B -> C rồi nối C -> A, API trả về HTTP 400 kèm thông báo rất rõ ràng.", 102),

                ("tf-s3-4", "ngoc",  "Hiện thẻ này đang bị chặn bởi 2 thẻ: giao diện IsBlocked và bug DeleteColumn. Xong 2 thẻ đó mình sẽ ký duyệt QA nhé.", 30),
                ("tf-s3-4", "lan",   "Ok Ngọc, Thảo với Đức đang đẩy nhanh tiến độ trong hôm nay để kịp đóng Sprint 3.", 26),
                ("tf-s3-4", "duc",   "Phần DeleteColumn mình đã dọn xong CardDependencies và CardComments, lát nữa đẩy PR nhờ anh Hùng review.", 10),

                ("tf-s3-5", "thao",  "Đã hiển thị badge đỏ số lượng thẻ đang chặn ngay trên card Kanban và vô hiệu hóa kéo thả sang cột Hoàn thành.", 36),
                ("tf-s3-5", "khanh", "Giao diện nhìn gọn lắm Thảo, chỉ cần tăng nhẹ độ tương phản chữ trên nền badge ở chế độ sáng là đẹp.", 28),
                ("tf-s3-5", "thao",  "Đã chỉnh màu chữ sang red-700 và đẩy lại commit mới rồi nha Khánh!", 18),

                ("tf-s3-6", "duc",   "Mình đã nối API GetWorkspaceAuditLogs và GetProjectAuditLogs, hiển thị bảng đối chiếu Before/After rõ từng trường.", 40),
                ("tf-s3-6", "minh",  "Nhớ xử lý trường hợp user thao tác đã bị Admin xóa mềm vẫn hiện đúng username trong lịch sử kiểm toán nhé.", 34),
                ("tf-s3-6", "duc",   "Dạ bên BE đã dùng IgnoreQueryFilters() khi join tên người thao tác nên không bị trống tên ạ.", 24),

                ("tf-s3-7", "lan",   "Hùng ơi thẻ Worker nhắc hạn này đã quá hạn 1 ngày rồi, hiện đang vướng chỗ nào để nhóm hỗ trợ không?", 28),
                ("tf-s3-7", "hung",  "Mình đang hoàn tất phần chống gửi thông báo lặp trong 20 giờ và fallback gửi cho ProjectLeader khi thẻ chưa gán Assignee.", 22),
                ("tf-s3-7", "ngoc",  "Lúc nào xong nhắn mình test case thẻ chưa gán người thực hiện sắp đến hạn luôn nhé.", 14),
                ("tf-s3-7", "hung",  "Chiều nay mình hoàn thiện xong unit test rồi mở PR ngay.", 6),

                ("tf-s3-8", "thao",  "Mình đang dựng biểu đồ năng suất theo từng thành viên. Với ProjectMember thì chỉ xem được thẻ của chính mình đúng không anh Minh?", 44),
                ("tf-s3-8", "minh",  "Đúng rồi, chỉ WorkspaceOwner và ProjectLeader mới có cờ IsTeamView = true để xem toàn đội.", 40),
                ("tf-s3-8", "lan",   "Nhớ bổ sung bộ lọc nhanh: Toàn dự án, Theo Board và Theo từng Sprint để hội đồng xem demo dễ hiểu nhé.", 20),

                ("tf-s3-9", "ngoc",  "Phát hiện khi xóa cột có thẻ đang là BlockingCard thì bản ghi CardDependency cũ không bị dọn theo.", 72),
                ("tf-s3-9", "duc",   "Mình đã tái hiện được lỗi và đang bổ sung RemoveRange CardDependencies tương tự DeleteBoard.", 48),
                ("tf-s3-9", "hung",  "Nhớ dọn luôn CardComments của các thẻ trong cột đó để tránh dữ liệu mồ côi nhé Đức.", 32),

                ("tf-s3-10", "duc",  "Đã thêm lọc theo Assignee và Priority, đang làm nốt đồng bộ query params lên URL để F5 không mất bộ lọc.", 16),
                ("tf-s3-11", "lan",  "Thẻ tài liệu API này đang chưa có ai nhận mà sắp đến hạn rồi, chiều họp Daily mình sẽ phân công cụ thể.", 12),

                // TF Kanban
                ("tf-kb-7", "minh",  "Lỗi tìm kiếm tiếng Việt trên màn Admin đang là ưu tiên Urgent, Hùng kiểm tra sớm giúp anh nhé.", 30),
                ("tf-kb-7", "hung",  "Em đang kiểm tra lại truy vấn GetUsers và xem xét thêm index pg_trgm cho Email/Username.", 18),
                ("tf-kb-8", "khanh", "Khi thẻ nằm gần đáy màn hình, dropdown chọn Assignee bị cắt mất nửa dưới do overflow-hidden của Modal.", 26),
                ("tf-kb-8", "thao",  "Mình đang chuyển sang dùng CDK Overlay để popup luôn tự động bật lên trên khi thiếu khoảng trống.", 12),
                ("tf-kb-6", "duc",   "Đã sửa xong lỗi không tăng CommentsCount realtime, nhờ Ngọc kiểm tra lại giúp trên môi trường staging.", 15),

                // AI Sprint 2 — Active
                ("ai-s2-1", "duc",   "Đã tạo xong 2 bảng AI_Conversations và AI_Messages kèm migration sạch sẽ.", 100),
                ("ai-s2-2", "mai",   "Từ điển lược đồ đã bổ sung đầy đủ mô tả quan hệ giữa Workspace -> Project -> Board -> Column -> Card -> Sprint.", 80),
                ("ai-s2-3", "hung",  "Bộ kiểm duyệt SQL chặn hoàn toàn các từ khóa ghi/xóa và bắt buộc phải có điều kiện lọc ProjectId.", 38),
                ("ai-s2-3", "minh",  "Rất tốt, nên chạy câu SQL bằng connection PostgreSQL có quyền READ-ONLY nữa để bảo mật 2 lớp.", 30),
                ("ai-s2-3", "hung",  "Ý hay quá anh, em ghi chú thêm vào phần trình bày kiến trúc bảo mật AI luôn.", 24),
                ("ai-s2-4", "mai",   "Prompt tiếng Việt mới đã giảm đáng kể tình trạng suy diễn ngoài tài liệu, luôn kèm trích dẫn tên file nguồn.", 20),
                ("ai-s2-5", "thao",  "Drawer chat AI đã hiển thị tốt bảng Markdown và khối mã SQL có nút sao chép nhanh.", 16),
                ("ai-s2-6", "ngoc",  "Khi hỏi câu thống kê 3 bảng JOIN kèm sắp xếp, API bị quá thời gian chờ khoảng 30 giây.", 28),
                ("ai-s2-6", "duc",   "Mình đã giảm số cột trả về và đặt timeout 15 giây kèm thông báo thân thiện nếu câu hỏi quá rộng.", 10),

                // OPS Kanban
                ("ops-4", "tuan",    "Đã cấu hình Serilog ghi JSON log theo ngày và gắn CorrelationId cho từng HTTP request.", 42),
                ("ops-5", "tuan",    "Script pg_dump chạy thử lúc 2h sáng thành công, file nén chỉ khoảng 4MB.", 22),
                ("ops-6", "nam",     "Khi chạy Angular trên https://localhost:4200 cần giữ AllowCredentials và đúng Origin trong CORS.", 14),

                // Nova Studio (MKT)
                ("mkt-kb-4", "quang", "Kịch bản video 2 phút đã rút gọn phần mở đầu, đi thẳng vào màn kéo thả Kanban và trợ lý AI ở giây thứ 20.", 32),
                ("mkt-kb-4", "huong", "Ổn rồi Quang ơi, chốt kịch bản này để Khánh tiến hành quay màn hình demo nhé.", 24),
                ("mkt-kb-5", "khanh", "Đã quay xong 70% cảnh thao tác thực tế, chỉ chờ hoàn thiện dashboard năng suất để quay nốt phân đoạn báo cáo.", 12),
                ("mkt-s2-2", "nam",   "Đã gắn GA4 event cho cả 3 nút CTA đăng ký dùng thử và kiểm tra dữ liệu đổ về DebugView.", 18),
                ("mkt-s2-3", "nam",   "Sau khi chuyển bộ ảnh sang WebP, điểm Lighthouse Performance đã tăng từ 78 lên 93.", 8),

                // Phòng Nghiên cứu ĐATN
                ("datn-3", "mai",    "Em đã viết xong Chương 3 phần kiến trúc RAG + pgvector, nhờ chị Vy và anh Minh góp ý giúp ạ.", 36),
                ("datn-3", "vy",     "Chị đọc qua thấy mạch lạc lắm, Mai bổ sung thêm sơ đồ luồng xử lý câu hỏi từ lúc user gửi đến lúc trả lời nhé.", 24),
                ("datn-4", "duc",    "Kịch bản demo 15 phút đã chia rõ 5 phần và gắn sẵn danh sách tài khoản test cho từng vai trò RBAC.", 14),
                ("datn-5", "vy",     "Đang tổng hợp biểu đồ năng suất từ dữ liệu thực tế của Sprint 1, Sprint 2 để đưa vào slide kết quả đạt được.", 9)
            };

            var seededComments = commentSpecs.Select(c =>
            {
                var card = seed.Card(c.CardKey);
                var ts = now.AddHours(-c.HoursAgo);
                var comment = new CardComment
                {
                    Id = Guid.NewGuid(),
                    CardId = card.Id,
                    UserId = seed.User(c.UserKey).Id,
                    ContentText = c.Text,
                    CreatedAt = ts,
                    UpdatedAt = ts
                };
                return (Comment: comment, Card: card, c.UserKey, c.HoursAgo);
            }).ToList();

            await context.CardComments.AddRangeAsync(seededComments.Select(x => x.Comment));

            // =========================================================================
            // 2. NOTIFICATIONS (40 thông báo — đủ 7 NotificationType, gắn đúng EntityId để điều hướng)
            // =========================================================================
            var notifications = new List<Notification>();

            void AddNoti(
                string receiverKey,
                string? senderKey,
                NotificationType type,
                string title,
                string content,
                EntityType? entityType,
                Guid? entityId,
                bool isRead,
                double hoursAgo)
            {
                var ts = now.AddHours(-hoursAgo);
                notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(),
                    ReceiverId = seed.User(receiverKey).Id,
                    SenderId = senderKey != null ? seed.User(senderKey).Id : null,
                    Type = type,
                    Title = title,
                    Content = content,
                    EntityType = entityType,
                    EntityId = entityId,
                    IsRead = isRead,
                    ReadAt = isRead ? ts.AddMinutes(20) : null,
                    CreatedAt = ts,
                    UpdatedAt = ts
                });
            }

            var wsTfId = seed.Workspace("techflow").Id;
            var wsNovaId = seed.Workspace("nova").Id;
            var wsDatnId = seed.Workspace("datn").Id;
            var projTfId = seed.Project("tf").Id;
            var projAiId = seed.Project("ai").Id;
            var projMktId = seed.Project("mkt").Id;
            var boardTfScrumId = seed.Board("tf-scrum").Id;
            var boardAiScrumId = seed.Board("ai-scrum").Id;
            var boardMktScrumId = seed.Board("mkt-scrum").Id;

            // Cho minh (WorkspaceOwner 1)
            AddNoti("minh", "ngoc", NotificationType.CommentMention, "Bình luận mới trên thẻ công việc",
                "ngoc.vu đã nhắc đến bạn trong thẻ \"Khắc phục lỗi chậm tải danh sách người dùng\"",
                EntityType.Card, seed.Card("tf-kb-7").Id, false, 1.5);
            AddNoti("minh", "hung", NotificationType.CommentMention, "Phản hồi về bảo mật AI",
                "hung.le đã phản hồi góp ý của bạn trên thẻ \"Triển khai bộ kiểm duyệt SQL chỉ cho phép SELECT\"",
                EntityType.Card, seed.Card("ai-s2-3").Id, false, 4);
            AddNoti("minh", "vy", NotificationType.WorkspaceInvite, "Được thêm vào không gian làm việc",
                "vy.truong đã thêm bạn vào không gian làm việc \"Phòng Nghiên cứu ĐATN\"",
                EntityType.Workspace, wsDatnId, true, 48);
            AddNoti("minh", "lan", NotificationType.SprintStarted, "Sprint mới đã bắt đầu",
                "lan.tran đã bắt đầu Sprint 3: Quản lý Sprint, Phụ thuộc & Báo cáo Năng suất.",
                EntityType.Board, boardTfScrumId, true, 120);
            AddNoti("minh", null, NotificationType.SystemAlert, "Báo cáo tổng quan tuần sẵn sàng",
                "Hệ thống đã tổng hợp báo cáo năng suất Sprint 2 của dự án TaskFlow.",
                EntityType.Project, projTfId, false, 10);

            // Cho lan (ProjectLeader TF)
            AddNoti("lan", null, NotificationType.DueDateReminder, "Thẻ chưa phân công sắp đến hạn",
                "Thẻ \"Viết tài liệu hướng dẫn sử dụng API trên Scalar OpenAPI\" chưa có người phụ trách và sắp đến hạn trong 24h.",
                EntityType.Card, seed.Card("tf-s3-11").Id, false, 1);
            AddNoti("lan", "ngoc", NotificationType.CommentMention, "Cập nhật tiến độ kiểm thử QA",
                "ngoc.vu đã bình luận trong thẻ \"Kiểm thử API CompleteSprint và chụp dữ liệu SprintCardSnapshot\"",
                EntityType.Card, seed.Card("tf-s3-4").Id, false, 3.5);
            AddNoti("lan", "hung", NotificationType.CommentMention, "Phản hồi về thẻ quá hạn",
                "hung.le đã cập nhật tiến độ thẻ \"Hoàn thiện Worker nhắc hạn công việc tự động\"",
                EntityType.Card, seed.Card("tf-s3-7").Id, false, 6);
            AddNoti("lan", "minh", NotificationType.ProjectInvite, "Được chỉ định làm Trưởng dự án",
                "minh.nguyen đã thêm bạn vào dự án \"Hệ thống Quản lý Công việc TaskFlow\" với vai trò ProjectLeader.",
                EntityType.Project, projTfId, true, 200);
            AddNoti("lan", "minh", NotificationType.WorkspaceInvite, "Được thêm vào không gian làm việc",
                "minh.nguyen đã thêm bạn vào không gian làm việc \"TechFlow Engineering\"",
                EntityType.Workspace, wsTfId, true, 240);

            // Cho hung (Senior BE + ProjectLeader AI)
            AddNoti("hung", null, NotificationType.DueDateReminder, "Thẻ công việc đã quá hạn",
                "Thẻ \"Hoàn thiện Worker nhắc hạn công việc tự động\" đã quá hạn 1 ngày.",
                EntityType.Card, seed.Card("tf-s3-7").Id, false, 2);
            AddNoti("hung", null, NotificationType.DueDateReminder, "Thẻ công việc đã quá hạn",
                "Thẻ \"Khắc phục lỗi chậm tải danh sách người dùng\" đã quá hạn 1 ngày.",
                EntityType.Card, seed.Card("tf-kb-7").Id, false, 2.5);
            AddNoti("hung", "lan", NotificationType.CardAssigned, "Bạn được giao công việc mới",
                "lan.tran đã giao cho bạn thẻ \"Hoàn thiện Worker nhắc hạn công việc tự động\"",
                EntityType.Card, seed.Card("tf-s3-7").Id, true, 96);
            AddNoti("hung", "minh", NotificationType.ProjectInvite, "Được thêm vào dự án mới",
                "minh.nguyen đã thêm bạn vào dự án \"Trợ lý AI & Tìm kiếm RAG\" với vai trò ProjectLeader.",
                EntityType.Project, projAiId, true, 180);
            AddNoti("hung", "mai", NotificationType.CommentMention, "Cập nhật Prompt RAG",
                "mai.dang đã chia sẻ kết quả tối ưu prompt tiếng Việt trong bảng AI Engine & RAG.",
                EntityType.Card, seed.Card("ai-s2-4").Id, false, 8);

            // Cho thao (Senior FE)
            AddNoti("thao", null, NotificationType.DueDateReminder, "Thẻ công việc sắp đến hạn",
                "Thẻ \"Tích hợp giao diện hiển thị thẻ bị chặn (IsBlocked) trên Kanban\" sẽ đến hạn trong chưa đầy 24 giờ.",
                EntityType.Card, seed.Card("tf-s3-5").Id, false, 1.2);
            AddNoti("thao", null, NotificationType.DueDateReminder, "Thẻ công việc sắp đến hạn",
                "Thẻ \"Sửa lỗi giao diện dropdown chọn người thực hiện bị che bởi khung Modal\" sắp đến hạn.",
                EntityType.Card, seed.Card("tf-kb-8").Id, false, 2);
            AddNoti("thao", "khanh", NotificationType.CommentMention, "Góp ý giao diện từ UI/UX",
                "khanh.do đã góp ý màu sắc badge trên thẻ \"Tích hợp giao diện hiển thị thẻ bị chặn\"",
                EntityType.Card, seed.Card("tf-s3-5").Id, true, 22);
            AddNoti("thao", "lan", NotificationType.CardAssigned, "Bạn được giao công việc mới",
                "lan.tran đã giao cho bạn thẻ \"Thiết kế Dashboard biểu đồ năng suất nhóm & cá nhân trên Angular\"",
                EntityType.Card, seed.Card("tf-s3-8").Id, true, 120);
            AddNoti("thao", "hung", NotificationType.SprintStarted, "Sprint AI mới đã bắt đầu",
                "hung.le đã bắt đầu Sprint 2: RAG Hội thoại & Text-to-SQL.",
                EntityType.Board, boardAiScrumId, false, 36);

            // Cho duc (Fullstack)
            AddNoti("duc", null, NotificationType.DueDateReminder, "Thẻ công việc đã quá hạn",
                "Thẻ \"Sửa lỗi không xóa liên kết phụ thuộc khi xóa cột chứa thẻ\" đã quá hạn 2 ngày.",
                EntityType.Card, seed.Card("tf-s3-9").Id, false, 1.8);
            AddNoti("duc", "ngoc", NotificationType.CardAssigned, "Lỗi mới cần xử lý",
                "ngoc.vu đã giao cho bạn thẻ \"Sửa lỗi không xóa liên kết phụ thuộc khi xóa cột chứa thẻ\"",
                EntityType.Card, seed.Card("tf-s3-9").Id, true, 84);
            AddNoti("duc", "hung", NotificationType.CommentMention, "Nhắc nhở dọn dữ liệu bình luận",
                "hung.le đã bình luận trong thẻ \"Sửa lỗi không xóa liên kết phụ thuộc khi xóa cột chứa thẻ\"",
                EntityType.Card, seed.Card("tf-s3-9").Id, false, 12);
            AddNoti("duc", "vy", NotificationType.CardAssigned, "Công việc Đồ án mới",
                "vy.truong đã giao cho bạn thẻ \"Xây dựng bộ kịch bản Demo trực tiếp trước Hội đồng Bảo vệ\"",
                EntityType.Card, seed.Card("datn-4").Id, true, 90);

            // Cho ngoc (QA)
            AddNoti("ngoc", "duc", NotificationType.CommentMention, "Sẵn sàng kiểm thử lại",
                "duc.hoang đã sửa lỗi và mời bạn kiểm thử lại thẻ \"Xử lý lỗi không cập nhật số đếm bình luận\"",
                EntityType.Card, seed.Card("tf-kb-6").Id, false, 5);
            AddNoti("ngoc", "lan", NotificationType.CardAssigned, "Nhiệm vụ kiểm thử Sprint 3",
                "lan.tran đã giao cho bạn thẻ \"Kiểm thử API CompleteSprint và chụp dữ liệu SprintCardSnapshot\"",
                EntityType.Card, seed.Card("tf-s3-4").Id, true, 110);
            AddNoti("ngoc", "hung", NotificationType.CardAssigned, "Đánh giá chất lượng AI",
                "hung.le đã giao cho bạn thẻ \"Đánh giá độ chính xác bộ 30 câu hỏi mẫu tiếng Việt\"",
                EntityType.Card, seed.Card("ai-s2-7").Id, false, 24);

            // Cho mai (AI Engineer)
            AddNoti("mai", "vy", NotificationType.CommentMention, "Góp ý Chương 3 Khóa luận",
                "vy.truong đã bình luận trong thẻ \"Hoàn thiện Chương 3: Thiết kế mô-đun Trợ lý AI\"",
                EntityType.Card, seed.Card("datn-3").Id, false, 6);
            AddNoti("mai", "hung", NotificationType.CardAssigned, "Nhiệm vụ Sprint 2 AI",
                "hung.le đã giao cho bạn thẻ \"Tối ưu Prompt RAG tiếng Việt có trích dẫn nguồn tài liệu\"",
                EntityType.Card, seed.Card("ai-s2-4").Id, true, 100);

            // Cho khanh & tuan & nam
            AddNoti("khanh", "huong", NotificationType.WorkspaceInvite, "Được thêm vào không gian làm việc",
                "huong.ly đã thêm bạn vào không gian làm việc \"Nova Digital Studio\"",
                EntityType.Workspace, wsNovaId, true, 160);
            AddNoti("khanh", "quang", NotificationType.CardAssigned, "Sản xuất video ra mắt",
                "quang.dinh đã giao cho bạn thẻ \"Quay và dựng video giới thiệu sản phẩm cho ngày ra mắt\"",
                EntityType.Card, seed.Card("mkt-kb-5").Id, false, 14);
            AddNoti("tuan", "minh", NotificationType.CardAssigned, "Cấu hình sao lưu dữ liệu",
                "minh.nguyen đã giao cho bạn thẻ \"Cấu hình sao lưu tự động PostgreSQL hàng đêm\"",
                EntityType.Card, seed.Card("ops-5").Id, false, 16);
            AddNoti("nam", "quang", NotificationType.SprintStarted, "Sprint mới tại Nova Studio",
                "quang.dinh đã bắt đầu Sprint 2: Tối ưu SEO & Tích hợp Analytics.",
                EntityType.Board, boardMktScrumId, false, 20);
            AddNoti("nam", "tuan", NotificationType.CardAssigned, "Kiểm tra CORS & Cookie",
                "tuan.bui đã giao cho bạn thẻ \"Kiểm tra cấu hình CORS & bảo mật Cookie HttpOnly\"",
                EntityType.Card, seed.Card("ops-6").Id, false, 9);

            // Cho huong, quang, vy
            AddNoti("huong", "quang", NotificationType.CommentMention, "Chờ duyệt kịch bản video",
                "quang.dinh đã cập nhật kịch bản trong thẻ \"Duyệt kịch bản video Demo 2 phút\"",
                EntityType.Card, seed.Card("mkt-kb-4").Id, false, 7);
            AddNoti("quang", "huong", NotificationType.ProjectInvite, "Phụ trách dự án ra mắt Q4",
                "huong.ly đã thêm bạn vào dự án \"Chiến dịch Ra mắt Sản phẩm Q4\" với vai trò ProjectLeader.",
                EntityType.Project, projMktId, true, 170);
            AddNoti("quang", "nam", NotificationType.CommentMention, "Báo cáo điểm Lighthouse",
                "nam.ngo đã cập nhật điểm Performance lên 93 trong thẻ \"Tối ưu kích thước ảnh WebP\"",
                EntityType.Card, seed.Card("mkt-s2-3").Id, false, 4);
            AddNoti("vy", "mai", NotificationType.CommentMention, "Hoàn thành bản nháp Chương 3",
                "mai.dang đã gửi bản nháp Chương 3 nhờ góp ý trong thẻ \"Hoàn thiện Chương 3: Thiết kế mô-đun Trợ lý AI\"",
                EntityType.Card, seed.Card("datn-3").Id, false, 11);
            AddNoti("vy", "duc", NotificationType.CommentMention, "Hoàn thiện kịch bản Demo",
                "duc.hoang đã chia sẻ kịch bản demo 15 phút trong thẻ \"Xây dựng bộ kịch bản Demo trực tiếp\"",
                EntityType.Card, seed.Card("datn-4").Id, true, 13);
            AddNoti("admin", null, NotificationType.SystemAlert, "Hệ thống khởi tạo dữ liệu mẫu thành công",
                "Đã khởi tạo đầy đủ 3 Workspace, 5 Project, 7 Board và dữ liệu Sprint mẫu sẵn sàng kiểm thử.",
                EntityType.Workspace, wsTfId, false, 0.5);

            await context.Notifications.AddRangeAsync(notifications);

            // =========================================================================
            // 3. ACTIVITY LOGS (~68 bản ghi — đúng định dạng JSON của AuditLogFactory & Handlers)
            // =========================================================================
            var activityLogs = new List<ActivityLog>();

            void AddLog(string actorKey, ActivityEntityType entityType, Guid entityId, ActivityActionType action, object details, double hoursAgo)
            {
                var ts = now.AddHours(-hoursAgo);
                activityLogs.Add(new ActivityLog
                {
                    Id = Guid.NewGuid(),
                    UserId = seed.User(actorKey).Id,
                    EntityType = entityType,
                    EntityId = entityId,
                    ActionType = action,
                    DetailsJson = JsonSerializer.Serialize(details, JsonOptions),
                    CreatedAt = ts,
                    UpdatedAt = ts
                });
            }

            // --- Workspace Audit Logs (format WorkspaceProjectAuditLogFactory: memberUserId, before, after) ---
            AddLog("minh", ActivityEntityType.Workspace, wsTfId, ActivityActionType.Created,
                new { memberUserId = (Guid?)null, before = (object?)null, after = new { name = "TechFlow Engineering", slug = "techflow-engineering" } }, 1320);
            foreach (var (memberKey, hrs) in new[] { ("lan", 1290d), ("hung", 1270d), ("thao", 1248d), ("duc", 1200d), ("ngoc", 1152d), ("khanh", 1128d), ("tuan", 1080d), ("mai", 1032d) })
            {
                AddLog("minh", ActivityEntityType.Workspace, wsTfId, ActivityActionType.MemberAdded,
                    new { memberUserId = seed.User(memberKey).Id, before = (object?)null, after = new { userId = seed.User(memberKey).Id, username = seed.User(memberKey).Username } }, hrs);
            }
            AddLog("minh", ActivityEntityType.Workspace, wsTfId, ActivityActionType.Updated,
                new
                {
                    memberUserId = (Guid?)null,
                    before = new { description = "Không gian làm việc khối Kỹ thuật." },
                    after = new { description = "Không gian làm việc chính của khối Kỹ thuật & Sản phẩm — phát triển nền tảng quản lý công việc tích hợp AI." }
                }, 48);

            AddLog("huong", ActivityEntityType.Workspace, wsNovaId, ActivityActionType.Created,
                new { memberUserId = (Guid?)null, before = (object?)null, after = new { name = "Nova Digital Studio", slug = "nova-digital-studio" } }, 912);
            AddLog("huong", ActivityEntityType.Workspace, wsNovaId, ActivityActionType.MemberAdded,
                new { memberUserId = seed.User("quang").Id, before = (object?)null, after = new { userId = seed.User("quang").Id, username = "quang.dinh" } }, 888);
            AddLog("huong", ActivityEntityType.Workspace, wsNovaId, ActivityActionType.MemberAdded,
                new { memberUserId = seed.User("khanh").Id, before = (object?)null, after = new { userId = seed.User("khanh").Id, username = "khanh.do" } }, 840);

            AddLog("vy", ActivityEntityType.Workspace, wsDatnId, ActivityActionType.Created,
                new { memberUserId = (Guid?)null, before = (object?)null, after = new { name = "Phòng Nghiên cứu ĐATN", slug = "phong-nghien-cuu-datn" } }, 720);
            AddLog("vy", ActivityEntityType.Workspace, wsDatnId, ActivityActionType.MemberAdded,
                new { memberUserId = seed.User("minh").Id, before = (object?)null, after = new { userId = seed.User("minh").Id, username = "minh.nguyen" } }, 696);

            // --- Project Audit Logs ---
            AddLog("minh", ActivityEntityType.Project, projTfId, ActivityActionType.Created,
                new { memberUserId = (Guid?)null, before = (object?)null, after = new { name = "Hệ thống Quản lý Công việc TaskFlow", projectKey = "TF" } }, 1200);
            AddLog("minh", ActivityEntityType.Project, projTfId, ActivityActionType.MemberAdded,
                new { memberUserId = seed.User("lan").Id, before = (object?)null, after = new { userId = seed.User("lan").Id, jobTitle = "Product Manager" } }, 1198);
            AddLog("lan", ActivityEntityType.Project, projTfId, ActivityActionType.MemberAdded,
                new { memberUserId = seed.User("hung").Id, before = (object?)null, after = new { userId = seed.User("hung").Id, jobTitle = "Senior Backend Engineer" } }, 1176);
            AddLog("lan", ActivityEntityType.Project, projTfId, ActivityActionType.MemberAdded,
                new { memberUserId = seed.User("thao").Id, before = (object?)null, after = new { userId = seed.User("thao").Id, jobTitle = "Senior Frontend Engineer" } }, 1175);
            AddLog("lan", ActivityEntityType.Project, projTfId, ActivityActionType.Updated,
                new
                {
                    memberUserId = (Guid?)null,
                    before = new { description = "Dự án quản lý công việc Kanban." },
                    after = new { description = "Dự án cốt lõi xây dựng Kanban, Scrum Sprint, phụ thuộc công việc, thông báo realtime và báo cáo năng suất." }
                }, 72);

            AddLog("minh", ActivityEntityType.Project, projAiId, ActivityActionType.Created,
                new { memberUserId = (Guid?)null, before = (object?)null, after = new { name = "Trợ lý AI & Tìm kiếm RAG", projectKey = "AI" } }, 768);
            AddLog("hung", ActivityEntityType.Project, projAiId, ActivityActionType.MemberAdded,
                new { memberUserId = seed.User("mai").Id, before = (object?)null, after = new { userId = seed.User("mai").Id, jobTitle = "AI / Data Engineer" } }, 744);

            AddLog("huong", ActivityEntityType.Project, projMktId, ActivityActionType.Created,
                new { memberUserId = (Guid?)null, before = (object?)null, after = new { name = "Chiến dịch Ra mắt Sản phẩm Q4", projectKey = "MKT" } }, 624);

            // --- Column Activities ---
            var tfCols = seed.BoardColumns["tf-scrum"];
            AddLog("lan", ActivityEntityType.Column, tfCols[0].Id, ActivityActionType.Created,
                new { title = tfCols[0].Title, boardId = boardTfScrumId, isDoneColumn = false }, 1170);
            AddLog("lan", ActivityEntityType.Column, tfCols[1].Id, ActivityActionType.Created,
                new { title = tfCols[1].Title, boardId = boardTfScrumId, isDoneColumn = false }, 1170);
            AddLog("lan", ActivityEntityType.Column, tfCols[2].Id, ActivityActionType.Updated,
                new { oldTitle = "Review", newTitle = tfCols[2].Title, boardId = boardTfScrumId, isDoneColumn = false }, 420);
            AddLog("lan", ActivityEntityType.Column, tfCols[3].Id, ActivityActionType.Created,
                new { title = tfCols[3].Title, boardId = boardTfScrumId, isDoneColumn = false }, 410);
            AddLog("lan", ActivityEntityType.Column, tfCols[4].Id, ActivityActionType.Updated,
                new { oldTitle = "Done", newTitle = tfCols[4].Title, boardId = boardTfScrumId, isDoneColumn = true }, 400);

            // --- Card Activities (đúng schema EntityActivityLoggedEvent của Create/Move/Update/Comment) ---
            void AddCardTimeline(string cardKey, string reporterKey, string? assigneeKey, string boardKey, int? movedFromCol, int currentCol, double createdHrsAgo)
            {
                var card = seed.Card(cardKey);
                var cols = seed.BoardColumns[boardKey];
                AddLog(reporterKey, ActivityEntityType.Card, card.Id, ActivityActionType.Created,
                    new { cardTitle = card.Title, columnTitle = cols[0].Title, boardId = seed.Board(boardKey).Id }, createdHrsAgo);

                if (assigneeKey != null)
                {
                    AddLog(reporterKey, ActivityEntityType.Card, card.Id, ActivityActionType.AssignedUser,
                        new { cardTitle = card.Title, assigneeId = seed.User(assigneeKey).Id, assigneeName = seed.User(assigneeKey).Username }, createdHrsAgo - 4);
                }

                if (movedFromCol.HasValue && movedFromCol.Value != currentCol)
                {
                    AddLog(assigneeKey ?? reporterKey, ActivityEntityType.Card, card.Id, ActivityActionType.MovedToColumn,
                        new
                        {
                            cardTitle = card.Title,
                            fromColumnId = cols[movedFromCol.Value].Id,
                            fromColumnTitle = cols[movedFromCol.Value].Title,
                            toColumnId = cols[currentCol].Id,
                            toColumnTitle = cols[currentCol].Title,
                            newPosition = card.Position
                        }, Math.Max(4, createdHrsAgo - 36));
                }

                if (card.IsCompleted)
                {
                    AddLog(assigneeKey ?? reporterKey, ActivityEntityType.Card, card.Id, ActivityActionType.Updated,
                        new { cardTitle = card.Title, field = "IsCompleted", oldIsCompleted = false, newIsCompleted = true }, Math.Max(2, createdHrsAgo - 60));
                }
            }

            AddCardTimeline("tf-s3-1", "lan", "minh", "tf-scrum", 2, 4, 240);
            AddCardTimeline("tf-s3-2", "minh", "hung", "tf-scrum", 2, 4, 230);
            AddCardTimeline("tf-s3-3", "lan", "khanh", "tf-scrum", 1, 4, 225);
            AddCardTimeline("tf-s3-4", "lan", "ngoc", "tf-scrum", 1, 3, 210);
            AddCardTimeline("tf-s3-5", "lan", "thao", "tf-scrum", 1, 2, 200);
            AddCardTimeline("tf-s3-6", "minh", "duc", "tf-scrum", 1, 2, 190);
            AddCardTimeline("tf-s3-7", "lan", "hung", "tf-scrum", 0, 1, 185);
            AddCardTimeline("tf-s3-8", "lan", "thao", "tf-scrum", 0, 1, 180);
            AddCardTimeline("tf-s3-9", "ngoc", "duc", "tf-scrum", 0, 1, 120);
            AddCardTimeline("tf-kb-7", "minh", "hung", "tf-kanban", 0, 1, 115);
            AddCardTimeline("ai-s2-3", "hung", "hung", "ai-scrum", 1, 2, 205);
            AddCardTimeline("ai-s2-5", "hung", "thao", "ai-scrum", 0, 1, 185);
            AddCardTimeline("mkt-kb-5", "quang", "khanh", "mkt-kanban", 0, 1, 140);
            AddCardTimeline("datn-3", "vy", "mai", "datn-kanban", 1, 2, 260);

            // Tự động sinh ActivityLog (Commented) đồng bộ 1-1 với toàn bộ 52 bình luận đã seed
            foreach (var (comment, card, userKey, hoursAgo) in seededComments)
            {
                var preview = comment.ContentText.Length > 80
                    ? comment.ContentText[..80] + "..."
                    : comment.ContentText;

                AddLog(userKey, ActivityEntityType.Card, card.Id, ActivityActionType.Commented,
                    new
                    {
                        cardTitle = card.Title,
                        commentId = comment.Id,
                        preview
                    }, hoursAgo);
            }

            // Thêm log UpdatedDueDate cho thẻ trọng tâm
            var c7 = seed.Card("tf-s3-7");
            AddLog("lan", ActivityEntityType.Card, c7.Id, ActivityActionType.UpdatedDueDate,
                new { cardTitle = c7.Title, oldDueDate = c7.DueDate?.AddDays(-2), newDueDate = c7.DueDate }, 140);

            await context.ActivityLogs.AddRangeAsync(activityLogs);
            await context.SaveChangesAsync();
        }
    }
}

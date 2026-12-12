namespace DATN_BE.Modules.Identity.Application.DTOs
{
    public class AdminOverviewDto
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int LockedUsers { get; set; }
        public int TotalWorkspaces { get; set; }
        public int TotalProjects { get; set; }
        public int TotalBoards { get; set; }
        public int TotalCards { get; set; }
        public int CompletedCards { get; set; }
        public int ActiveSprints { get; set; }
        public int TotalLoginsLast7Days { get; set; }
        public int FailedLoginsLast7Days { get; set; }
        public int ActiveSessionsCount { get; set; }

        public List<UserManagementDto> RecentUsers { get; set; } = new();
        public List<AdminLoginHistoryDto> RecentFailedLogins { get; set; } = new();
    }
}

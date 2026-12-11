using DATN_BE.Modules.ProjectManagement.Domain.Enum;

namespace DATN_BE.Modules.ProjectManagement.Application.DTOs
{
    public class ProjectProductivityReportDto
    {
        public Guid ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;

        public Guid? BoardId { get; set; }
        public string? BoardTitle { get; set; }
        public BoardType? BoardType { get; set; }
        public Guid? SprintId { get; set; }
        public string? SprintName { get; set; }
        public DateTimeOffset? FromDate { get; set; }
        public DateTimeOffset? ToDate { get; set; }
        public string DataSource { get; set; } = "Live";

        public bool IsTeamView { get; set; }
        public ProductivitySummaryDto Summary { get; set; } = new();
        public List<MemberProductivityDto> Members { get; set; } = new();
    }
}

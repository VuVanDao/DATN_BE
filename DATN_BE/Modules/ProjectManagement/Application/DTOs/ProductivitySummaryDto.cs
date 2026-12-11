namespace DATN_BE.Modules.ProjectManagement.Application.DTOs
{
    public class ProductivitySummaryDto
    {
        public int EvaluatedMemberCount { get; set; }
        public int TotalAssignedTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int OverdueUnfinishedTasks { get; set; }
        public int CarryOverTasks { get; set; }
        public double? AverageProductivityScore { get; set; }
        public double? AverageCompletionRate { get; set; }
        public double? AverageOnTimeRate { get; set; }
    }
}

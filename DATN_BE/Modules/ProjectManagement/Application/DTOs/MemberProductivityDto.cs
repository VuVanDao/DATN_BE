using DATN_BE.Modules.ProjectManagement.Domain.Enum;

namespace DATN_BE.Modules.ProjectManagement.Application.DTOs
{
    public class MemberProductivityDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? JobTitle { get; set; }

        // thong ke task
        public int TotalAssignedTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int CompletedOnTimeTasks { get; set; }
        public int CompletedLateTasks { get; set; }
        public int OverdueUnfinishedTasks { get; set; }
        public int CarryOverTasks { get; set; }

        // trong so va Story point
        public int TotalAssignedWeight { get; set; }
        public int CompletedWeight { get; set; }
        public int TotalStoryPoints { get; set; }
        public int CompletedStoryPoints { get; set; }

        public double CompletionRate { get; set; } // ti le hoan thanh
        public double? OnTimeRate { get; set; }// ti le dung han
        public double WeightedCompletionRate { get; set; }
        public double? AverageCycleTimeHours { get; set; }
        // tong diem, xep loai
        public double? ProductivityScore { get; set; }
        public ProductivityLevel Level { get; set; } = ProductivityLevel.NoData;
    }
}

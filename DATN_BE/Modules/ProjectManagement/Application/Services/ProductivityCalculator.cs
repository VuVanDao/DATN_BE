using DATN_BE.Modules.ProjectManagement.Application.DTOs;
using DATN_BE.Modules.ProjectManagement.Domain.Enum;
using DATN_BE.Modules.Task.Domain.Enum;

namespace DATN_BE.Modules.ProjectManagement.Application.Services
{
    public sealed class ProductivityTaskItem
    {
        public Guid AssigneeId { get; init; }
        public bool IsCompleted { get; init; }
        public DateTimeOffset? EffectiveDeadline { get; init; }
        public DateTimeOffset? CompletedAt { get; init; }
        public DateTimeOffset? StartedAt { get; init; }
        public int Weight { get; init; }
        public int StoryPoints { get; init; }
        public bool IsCarriedOver { get; init; }
        public bool? LockedOnTimeResult { get; init; }
    }
    public static class ProductivityCalculator
    {
        private const double CompletionWeightRatio = 0.4;
        private const double OnTimeWeightRatio = 0.4;
        private const double EffortWeightRatio = 0.2;
        public static int ResolveWeight(int? storyPoints, CardPriority priority)
        {
            if (storyPoints.HasValue && storyPoints.Value > 0)
            {
                return storyPoints.Value;
            }

            return priority switch
            {
                CardPriority.Low => 1,
                CardPriority.Medium => 2,
                CardPriority.High => 3,
                CardPriority.Urgent => 4,
                _ => 1
            };
        }
        public static MemberProductivityDto CalculateMember(
            ProjectMemberDto member,
            IReadOnlyList<ProductivityTaskItem> tasks,
            DateTimeOffset evaluationTime)
        {
            var dto = new MemberProductivityDto
            {
                UserId = member.UserId,
                Username = member.Username,
                Email = member.Email,
                AvatarUrl = member.AvatarUrl,
                RoleName = member.RoleName,
                JobTitle = member.JobTitle
            };
            if (tasks.Count == 0)
            {
                dto.Level = ProductivityLevel.NoData;
                return dto;
            }
            int completedTasks = 0;
            int completedOnTime = 0;
            int completedLate = 0;
            int completedWithDeadline = 0;
            int overdueUnfinished = 0;
            int missedDeadlineOrSprintUnfinished = 0;
            int carryOverTasks = 0;

            int totalWeight = 0;
            int completedWeight = 0;
            int totalStoryPoints = 0;
            int completedStoryPoints = 0;

            double totalCycleTimeHours = 0;
            int cycleTimeCount = 0;

            foreach (var task in tasks)
            {
                totalWeight += task.Weight;
                totalStoryPoints += task.StoryPoints;

                if (task.IsCompleted)
                {
                    completedTasks++;
                    completedWeight += task.Weight;
                    completedStoryPoints += task.StoryPoints;

                    if (task.LockedOnTimeResult.HasValue)
                    {
                        completedWithDeadline++;
                        if (task.LockedOnTimeResult.Value) completedOnTime++;
                        else completedLate++;
                    }
                    else if (task.EffectiveDeadline.HasValue)
                    {
                        completedWithDeadline++;
                        var doneAt = task.CompletedAt ?? evaluationTime;
                        if (doneAt <= task.EffectiveDeadline.Value) completedOnTime++;
                        else completedLate++;
                    }
                    if (task.StartedAt.HasValue && task.CompletedAt.HasValue && task.CompletedAt.Value >= task.StartedAt.Value)
                    {
                        totalCycleTimeHours += (task.CompletedAt.Value - task.StartedAt.Value).TotalHours;
                        cycleTimeCount++;
                    }
                }
                else
                {
                    if (task.IsCarriedOver)
                    {
                        carryOverTasks++;
                    }
                    var isOverdue = task.EffectiveDeadline.HasValue && evaluationTime > task.EffectiveDeadline.Value;
                    if (isOverdue)
                    {
                        overdueUnfinished++;
                    }
                    if (isOverdue || task.IsCarriedOver)
                    {
                        missedDeadlineOrSprintUnfinished++;
                    }
                }
            }
            var totalAssigned = tasks.Count;
            var completionRate = Math.Round((double)completedTasks / totalAssigned * 100, 2);

            var onTimeDenominator = completedWithDeadline + missedDeadlineOrSprintUnfinished;
            double? onTimeRate = onTimeDenominator > 0
               ? Math.Round((double)completedOnTime / onTimeDenominator * 100, 2)
               : null;

            var weightedCompletionRate = totalWeight > 0
               ? Math.Round((double)completedWeight / totalWeight * 100, 2)
               : completionRate;

            var score = onTimeRate.HasValue
               ? Math.Round(
                   CompletionWeightRatio * completionRate +
                   OnTimeWeightRatio * onTimeRate.Value +
                   EffortWeightRatio * weightedCompletionRate, 2)
               : Math.Round(
                   (CompletionWeightRatio * completionRate + EffortWeightRatio * weightedCompletionRate) /
                   (CompletionWeightRatio + EffortWeightRatio), 2);

            dto.TotalAssignedTasks = totalAssigned;
            dto.CompletedTasks = completedTasks;
            dto.InProgressTasks = totalAssigned - completedTasks;
            dto.CompletedOnTimeTasks = completedOnTime;
            dto.CompletedLateTasks = completedLate;
            dto.OverdueUnfinishedTasks = overdueUnfinished;
            dto.CarryOverTasks = carryOverTasks;

            dto.TotalAssignedWeight = totalWeight;
            dto.CompletedWeight = completedWeight;
            dto.TotalStoryPoints = totalStoryPoints;
            dto.CompletedStoryPoints = completedStoryPoints;

            dto.CompletionRate = completionRate;
            dto.OnTimeRate = onTimeRate;
            dto.WeightedCompletionRate = weightedCompletionRate;

            dto.AverageCycleTimeHours = cycleTimeCount > 0
                ? Math.Round(totalCycleTimeHours / cycleTimeCount, 1)
                : null;

            dto.ProductivityScore = score;

            dto.Level = score switch
            {
                >= 85 => ProductivityLevel.Excellent,
                >= 70 => ProductivityLevel.Good,
                >= 50 => ProductivityLevel.Average,
                _ => ProductivityLevel.NeedsAttention
            };
            return dto;
        }

        public static ProductivitySummaryDto CalculateSummary(IReadOnlyList<MemberProductivityDto> members)
        {
            var evaluated = members.Where(m => m.TotalAssignedTasks > 0).ToList();
            var withOnTime = evaluated.Where(m => m.OnTimeRate.HasValue).ToList();

            return new ProductivitySummaryDto
            {
                EvaluatedMemberCount = evaluated.Count,
                TotalAssignedTasks = evaluated.Sum(m => m.TotalAssignedTasks),
                CompletedTasks = evaluated.Sum(m => m.CompletedTasks),
                OverdueUnfinishedTasks = evaluated.Sum(m => m.OverdueUnfinishedTasks),
                CarryOverTasks = evaluated.Sum(m => m.CarryOverTasks),
                AverageProductivityScore = evaluated.Count > 0
                    ? Math.Round(evaluated.Average(m => m.ProductivityScore!.Value), 2)
                    : null,
                AverageCompletionRate = evaluated.Count > 0
                    ? Math.Round(evaluated.Average(m => m.CompletionRate), 2)
                    : null,
                AverageOnTimeRate = withOnTime.Count > 0
                    ? Math.Round(withOnTime.Average(m => m.OnTimeRate!.Value), 2)
                    : null
            };
        }
    }
}

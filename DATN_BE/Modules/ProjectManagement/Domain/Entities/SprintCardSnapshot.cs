using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DATN_BE.Modules.Identity.Domain.Entities;
using DATN_BE.Modules.Task.Domain.Entities;
using DATN_BE.Modules.Task.Domain.Enum;
using DATN_BE.Shared.Domain;

namespace DATN_BE.Modules.ProjectManagement.Domain.Entities
{
    public class SprintCardSnapshot : BaseEntity
    {
        public Guid SprintId { get; set; }
        public Sprint Sprint { get; set; } = null!;
        public Guid CardId { get; set; }
        public Card Card { get; set; } = null!;
        public Guid? AssigneeId { get; set; }
        public User? Assignee { get; set; }
        public string CardTitle { get; set; } = string.Empty;
        public CardPriority Priority { get; set; } = CardPriority.Low;
        public int? StoryPoints { get; set; }
        public DateTimeOffset? DueDate { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public bool WasCompleted { get; set; }
        public bool WasOnTime { get; set; }
        public bool IsCarriedOver { get; set; }
    }
}
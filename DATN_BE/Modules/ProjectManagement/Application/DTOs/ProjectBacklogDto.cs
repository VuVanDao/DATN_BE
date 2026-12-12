using DATN_BE.Modules.Task.Application.DTOs;

namespace DATN_BE.Modules.ProjectManagement.Application.DTOs
{
    public class ProjectBacklogDto
    {
        public Guid ProjectId { get; set; }
        public Guid? BoardId { get; set; }
        public string? BoardTitle { get; set; }
        public Guid? DefaultScrumColumnId { get; set; }
        public SprintDto? ActiveSprint { get; set; }
        public List<SprintDto> FutureSprints { get; set; } = new();
        public List<CardDto> ProductBacklogItems { get; set; } = new();
        public int ProductBacklogTotalItems { get; set; }
        public int ProductBacklogTotalStoryPoints { get; set; }
    }
}

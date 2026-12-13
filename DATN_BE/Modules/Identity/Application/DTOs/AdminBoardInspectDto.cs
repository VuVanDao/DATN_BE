namespace DATN_BE.Modules.Identity.Application.DTOs
{
    public class AdminBoardInspectDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public Guid ProjectId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string ProjectKey { get; set; } = string.Empty;
        public Guid WorkspaceId { get; set; }
        public string WorkspaceName { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
        public List<AdminInspectColumnDto> Columns { get; set; } = new();
    }

    public class AdminInspectColumnDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Position { get; set; }
        public bool IsDoneColumn { get; set; }
        public List<AdminInspectCardDto> Cards { get; set; } = new();
    }

    public class AdminInspectCardDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Position { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public int? StoryPoints { get; set; }
        public DateTimeOffset? StartDate { get; set; }
        public DateTimeOffset? DueDate { get; set; }
        public bool IsCompleted { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
        public string? AssigneeName { get; set; }
        public string ReporterName { get; set; } = string.Empty;
        public string? SprintName { get; set; }
        public int CommentsCount { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}

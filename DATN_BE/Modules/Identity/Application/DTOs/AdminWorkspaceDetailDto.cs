namespace DATN_BE.Modules.Identity.Application.DTOs
{
    public class AdminWorkspaceDetailDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Description { get; set; }
        public Guid OwnerId { get; set; }
        public string OwnerUsername { get; set; } = string.Empty;
        public string OwnerEmail { get; set; } = string.Empty;
        public bool OwnerIsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTimeOffset? DeletedAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        public List<AdminWorkspaceMemberDto> Members { get; set; } = new();
        public List<AdminProjectSummaryDto> Projects { get; set; } = new();
    }

    public class AdminWorkspaceMemberDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTimeOffset JoinAt { get; set; }
    }

    public class AdminProjectSummaryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ProjectKey { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int MembersCount { get; set; }
        public int SprintsCount { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public List<AdminBoardSummaryDto> Boards { get; set; } = new();
    }

    public class AdminBoardSummaryDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int ColumnsCount { get; set; }
        public int TotalCards { get; set; }
        public int CompletedCards { get; set; }
        public int SprintsCount { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}

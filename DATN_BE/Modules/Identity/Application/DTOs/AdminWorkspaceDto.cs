namespace DATN_BE.Modules.Identity.Application.DTOs
{
    public class AdminWorkspaceDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Description { get; set; }
        public Guid OwnerId { get; set; }
        public string OwnerUsername { get; set; } = string.Empty;
        public string OwnerEmail { get; set; } = string.Empty;
        public bool OwnerIsActive { get; set; }
        public int MembersCount { get; set; }
        public int ProjectsCount { get; set; }
        public bool IsDeleted { get; set; }
        public DateTimeOffset? DeletedAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}

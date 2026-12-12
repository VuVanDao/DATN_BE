using DATN_BE.Modules.Identity.Domain.Entities;
using DATN_BE.Modules.ProjectManagement.Domain.Entities;
using DATN_BE.Modules.Task.Domain.Entities;
using DATN_BE.Modules.Workspaces.Domain.Entities;

namespace DATN_BE.Shared.Infrastructure.Persistence.Seeding
{
    internal sealed class DemoSeedContext
    {
        public DateTimeOffset Now { get; } = DateTimeOffset.UtcNow;

        public Dictionary<string, Role> Roles { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, User> Users { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Workspace> Workspaces { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Project> Projects { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Board> Boards { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, List<Column>> BoardColumns { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Sprint> Sprints { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, Card> Cards { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Role Role(string name) => Roles[name];
        public User User(string key) => Users[key];
        public Workspace Workspace(string key) => Workspaces[key];
        public Project Project(string key) => Projects[key];
        public Board Board(string key) => Boards[key];
        public Sprint Sprint(string key) => Sprints[key];
        public Card Card(string key) => Cards[key];

        public Column Col(string boardKey, int position) => BoardColumns[boardKey][position];
        public Column DoneCol(string boardKey) => BoardColumns[boardKey].First(c => c.IsDoneColumn);
    }
}

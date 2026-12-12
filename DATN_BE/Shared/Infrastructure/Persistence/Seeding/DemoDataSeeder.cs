using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DATN_BE.Shared.Infrastructure.Persistence.Seeding
{
    public static class DemoDataSeeder
    {
        /// <summary>
        /// Chỉ seed dữ liệu mẫu một lần duy nhất khi database chưa có bất kỳ Workspace nào.
        /// Chạy toàn bộ trong một transaction (với DB quan hệ) để đảm bảo tính toàn vẹn dữ liệu.
        /// </summary>
        public static async Task SeedAsync(ApplicationDbContext context, ILogger? logger = null)
        {
            var hasDemoData = await context.Workspaces.IgnoreQueryFilters().AnyAsync();
            if (hasDemoData)
            {
                return;
            }

            logger?.LogInformation("Bắt đầu khởi tạo dữ liệu mẫu (Demo Seed Data)...");

            var seed = new DemoSeedContext();

            if (context.Database.IsRelational())
            {
                await using var transaction = await context.Database.BeginTransactionAsync();
                try
                {
                    await RunSeedPipelineAsync(context, seed);
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            else
            {
                await RunSeedPipelineAsync(context, seed);
            }

            logger?.LogInformation(
                "Hoàn tất khởi tạo dữ liệu mẫu: {Users} users, {Workspaces} workspaces, {Projects} projects, {Boards} boards, {Sprints} sprints, {Cards} cards.",
                seed.Users.Count,
                seed.Workspaces.Count,
                seed.Projects.Count,
                seed.Boards.Count,
                seed.Sprints.Count,
                seed.Cards.Count);
        }

        private static async Task RunSeedPipelineAsync(ApplicationDbContext context, DemoSeedContext seed)
        {
            await IdentityDemoSeeder.SeedAsync(context, seed);
            await WorkspaceProjectDemoSeeder.SeedAsync(context, seed);
            await SprintCardDemoSeeder.SeedAsync(context, seed);
            await CollaborationDemoSeeder.SeedAsync(context, seed);
        }
    }
}

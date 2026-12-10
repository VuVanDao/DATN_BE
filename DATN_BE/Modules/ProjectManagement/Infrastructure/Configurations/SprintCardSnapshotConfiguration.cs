using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DATN_BE.Modules.ProjectManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DATN_BE.Modules.ProjectManagement.Infrastructure.Configurations
{
    public class SprintCardSnapshotConfiguration : IEntityTypeConfiguration<SprintCardSnapshot>
    {
        public void Configure(EntityTypeBuilder<SprintCardSnapshot> builder)
        {
            builder.ToTable("SprintCardSnapshots");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.CardTitle)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(x => x.Priority)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.HasOne(x => x.Sprint)
                .WithMany(s => s.CardSnapshots)
                .HasForeignKey(x => x.SprintId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Card)
                .WithMany()
                .HasForeignKey(x => x.CardId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Assignee)
                .WithMany()
                .HasForeignKey(x => x.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(x => new { x.SprintId, x.CardId }).IsUnique();

            builder.HasIndex(x => new { x.SprintId, x.AssigneeId });
        }
    }
}

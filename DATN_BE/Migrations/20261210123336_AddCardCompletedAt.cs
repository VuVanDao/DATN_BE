using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DATN_BE.Migrations
{
    /// <inheritdoc />
    public partial class AddCardCompletedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cards_AssigneeId",
                table: "Cards");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CompletedAt",
                table: "Cards",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cards_AssigneeId_CompletedAt",
                table: "Cards",
                columns: new[] { "AssigneeId", "CompletedAt" });
            migrationBuilder.Sql(
    """UPDATE "Cards" SET "CompletedAt" = "UpdatedAt" WHERE "IsCompleted" = TRUE AND "CompletedAt" IS NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cards_AssigneeId_CompletedAt",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "Cards");

            migrationBuilder.CreateIndex(
                name: "IX_Cards_AssigneeId",
                table: "Cards",
                column: "AssigneeId");
        }
    }
}

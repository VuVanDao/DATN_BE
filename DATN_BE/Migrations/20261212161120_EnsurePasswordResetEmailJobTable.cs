using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DATN_BE.Migrations
{
    /// <inheritdoc />
    public partial class EnsurePasswordResetEmailJobTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS "PasswordResetSendBytEmailJob" (
                    "Id" uuid NOT NULL,
                    "PasswordResetTokenId" uuid NOT NULL,
                    "ToEmail" character varying(250) NOT NULL,
                    "Status" character varying(20) NOT NULL,
                    "Attempts" integer NOT NULL,
                    "NextAttemptAt" timestamp with time zone NULL,
                    "SentAt" timestamp with time zone NULL,
                    "LastError" character varying(2000) NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL,
                    "UpdatedAt" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_PasswordResetSendBytEmailJob" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_PasswordResetSendBytEmailJob_PasswordResetTokens_PasswordResetTokenId"
                        FOREIGN KEY ("PasswordResetTokenId") REFERENCES "PasswordResetTokens" ("Id") ON DELETE CASCADE
                );

                CREATE INDEX IF NOT EXISTS "IX_PasswordResetSendBytEmailJob_PasswordResetTokenId"
                    ON "PasswordResetSendBytEmailJob" ("PasswordResetTokenId");

                CREATE INDEX IF NOT EXISTS "IX_PasswordResetSendBytEmailJob_Status_NextAttemptAt"
                    ON "PasswordResetSendBytEmailJob" ("Status", "NextAttemptAt");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS "PasswordResetSendBytEmailJob";
                """);
        }
    }
}

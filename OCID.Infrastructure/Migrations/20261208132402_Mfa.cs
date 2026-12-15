using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OCID.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Mfa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserApplicationMfas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstConnexion = table.Column<bool>(type: "bit", nullable: false),
                    SecretEncrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PendingSecretEncrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConfiguredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastUsedTimeStep = table.Column<long>(type: "bigint", nullable: false),
                    FailedAttempts = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserApplicationMfas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserApplicationMfas_UserId_ApplicationId",
                table: "UserApplicationMfas",
                columns: new[] { "UserId", "ApplicationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserApplicationMfas");
        }
    }
}

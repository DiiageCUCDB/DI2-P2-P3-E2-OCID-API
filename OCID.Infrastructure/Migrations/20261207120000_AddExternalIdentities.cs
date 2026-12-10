using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OCID.Infrastructure.Data;

#nullable disable

namespace OCID.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261207120000_AddExternalIdentities")]
public partial class AddExternalIdentities : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ExternalIdentities",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Provider = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                ProtectedAccessToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ProtectedRefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                AccessTokenExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                GrantedScopes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ExternalIdentities", x => x.Id);
                table.ForeignKey(
                    name: "FK_ExternalIdentities_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ExternalIdentities_Provider_Subject",
            table: "ExternalIdentities",
            columns: new[] { "Provider", "Subject" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ExternalIdentities_UserId_Provider",
            table: "ExternalIdentities",
            columns: new[] { "UserId", "Provider" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ExternalIdentities");
    }
}
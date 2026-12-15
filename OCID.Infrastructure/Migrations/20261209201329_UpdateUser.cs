using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OCID.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeactivatedAt",
                table: "UserScopes");

            migrationBuilder.RenameColumn(
                name: "IsOverlord",
                table: "Users",
                newName: "IsDisabled");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "IsDisabled",
                table: "Users",
                newName: "IsOverlord");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeactivatedAt",
                table: "UserScopes",
                type: "datetimeoffset",
                nullable: true);
        }
    }
}

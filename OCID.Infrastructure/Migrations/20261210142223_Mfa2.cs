using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OCID.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Mfa2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LockedUntil",
                table: "UserApplicationMfas",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LockedUntil",
                table: "UserApplicationMfas");
        }
    }
}

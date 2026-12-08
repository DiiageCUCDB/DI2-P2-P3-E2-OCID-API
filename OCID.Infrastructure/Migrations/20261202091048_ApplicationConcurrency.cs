using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OCID.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ApplicationConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Rattrapage : renommage fait dans l'entité UserScope sans migration associée.
            migrationBuilder.RenameColumn(
                name: "ExpiresAt",
                table: "UserScopes",
                newName: "DeactivatedAt");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Applications",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "Applications",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            // Les applications existantes n'ont jamais été modifiées : UpdatedAt = CreatedAt.
            migrationBuilder.Sql("UPDATE [Applications] SET [UpdatedAt] = [CreatedAt];");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Applications");

            migrationBuilder.RenameColumn(
                name: "DeactivatedAt",
                table: "UserScopes",
                newName: "ExpiresAt");
        }
    }
}

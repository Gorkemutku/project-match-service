using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectMatch.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "ApplicationDeadline",
                table: "ProjectPosts",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProjectRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectPostId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RequiredSkills = table.Column<List<string>>(type: "text[]", nullable: false),
                    Capacity = table.Column<int>(type: "integer", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectRoles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectRoles_ProjectPosts_ProjectPostId",
                        column: x => x.ProjectPostId,
                        principalTable: "ProjectPosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectRoles_ProjectPostId",
                table: "ProjectRoles",
                column: "ProjectPostId");

            // Kolon silinmeden önce eski ilanların yetenekleri "Genel" adlı role taşınır.
            migrationBuilder.Sql("""
                INSERT INTO "ProjectRoles" ("Id", "ProjectPostId", "Title", "RequiredSkills", "Capacity", "SortOrder")
                SELECT gen_random_uuid(), "Id", 'Genel', "RequiredSkills", 1, 0
                FROM "ProjectPosts";
                """);

            migrationBuilder.DropColumn(
                name: "RequiredSkills",
                table: "ProjectPosts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApplicationDeadline",
                table: "ProjectPosts");

            migrationBuilder.AddColumn<List<string>>(
                name: "RequiredSkills",
                table: "ProjectPosts",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            // Geri dönüşte ilk rolün yetenekleri ilana geri yazılır.
            migrationBuilder.Sql("""
                UPDATE "ProjectPosts" p
                SET "RequiredSkills" = r."RequiredSkills"
                FROM "ProjectRoles" r
                WHERE r."ProjectPostId" = p."Id" AND r."SortOrder" = 0;
                """);

            migrationBuilder.DropTable(
                name: "ProjectRoles");
        }
    }
}

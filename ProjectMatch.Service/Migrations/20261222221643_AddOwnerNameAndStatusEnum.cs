using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProjectMatch.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerNameAndStatusEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eskiden serbest metindi ("OPEN", "CLOSED", ...). Kolon daralmadan önce enum adlarına çevrilir.
            migrationBuilder.Sql("""
                UPDATE "ProjectPosts"
                SET "Status" = CASE WHEN upper(trim("Status")) = 'OPEN' THEN 'Open' ELSE 'Closed' END;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "ProjectPosts",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "OwnerName",
                table: "ProjectPosts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Bilinmiyor"); // Eski kayıtların adı bilinmiyor.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OwnerName",
                table: "ProjectPosts");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "ProjectPosts",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16);
        }
    }
}

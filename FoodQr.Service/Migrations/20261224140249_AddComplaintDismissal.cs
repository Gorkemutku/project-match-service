using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodQr.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddComplaintDismissal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DismissedAt",
                table: "MealQrComplaints",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DismissedByName",
                table: "MealQrComplaints",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DismissedByUserId",
                table: "MealQrComplaints",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DismissedAt",
                table: "MealQrComplaints");

            migrationBuilder.DropColumn(
                name: "DismissedByName",
                table: "MealQrComplaints");

            migrationBuilder.DropColumn(
                name: "DismissedByUserId",
                table: "MealQrComplaints");
        }
    }
}

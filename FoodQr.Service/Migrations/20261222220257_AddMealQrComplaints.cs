using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodQr.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddMealQrComplaints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MealQrComplaints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReporterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MealQrComplaints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MealQrComplaints_MealQrOffers_OfferId",
                        column: x => x.OfferId,
                        principalTable: "MealQrOffers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MealQrComplaints_OfferId",
                table: "MealQrComplaints",
                column: "OfferId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MealQrComplaints_SellerUserId",
                table: "MealQrComplaints",
                column: "SellerUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MealQrComplaints");
        }
    }
}

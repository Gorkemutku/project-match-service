using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodQr.Service.Migrations
{
    /// <inheritdoc />
    public partial class InitialFoodQr : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MealQrOffers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    BuyerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    MealDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DiningHall = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    QrStorageKey = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MealQrOffers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MealQrRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OfferId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequesterUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MealQrRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MealQrRequests_MealQrOffers_OfferId",
                        column: x => x.OfferId,
                        principalTable: "MealQrOffers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MealQrOffers_MealDate_BuyerUserId",
                table: "MealQrOffers",
                columns: new[] { "MealDate", "BuyerUserId" },
                unique: true,
                filter: "\"BuyerUserId\" IS NOT NULL AND \"Status\" IN ('Transferred', 'Completed')");

            migrationBuilder.CreateIndex(
                name: "IX_MealQrOffers_MealDate_SellerUserId",
                table: "MealQrOffers",
                columns: new[] { "MealDate", "SellerUserId" },
                unique: true,
                filter: "\"Status\" IN ('Available', 'Transferred', 'Completed')");

            migrationBuilder.CreateIndex(
                name: "IX_MealQrRequests_OfferId_RequesterUserId",
                table: "MealQrRequests",
                columns: new[] { "OfferId", "RequesterUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MealQrRequests");

            migrationBuilder.DropTable(
                name: "MealQrOffers");
        }
    }
}

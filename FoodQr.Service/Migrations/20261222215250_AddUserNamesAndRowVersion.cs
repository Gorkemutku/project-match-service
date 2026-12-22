using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodQr.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddUserNamesAndRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RequesterName",
                table: "MealQrRequests",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Bilinmiyor"); // Eski kayıtların adı bilinmiyor.

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "MealQrRequests",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<string>(
                name: "SellerName",
                table: "MealQrOffers",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Bilinmiyor"); // Eski kayıtların adı bilinmiyor.

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "MealQrOffers",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequesterName",
                table: "MealQrRequests");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "MealQrRequests");

            migrationBuilder.DropColumn(
                name: "SellerName",
                table: "MealQrOffers");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "MealQrOffers");
        }
    }
}

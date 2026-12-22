using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodQr.Service.Migrations
{
    /// <inheritdoc />
    public partial class AddMealPeriodAndOfferedOn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MealPeriod",
                table: "MealQrOffers",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Lunch");

            migrationBuilder.AddColumn<DateOnly>(
                name: "OfferedOn",
                table: "MealQrOffers",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            // Eski kayıtlar: öğün bilgisi yoktu, öğle kabul edilir; boş alanlar buna göre doldurulur.
            // Benzersiz index'ten önce çalışmalı, yoksa hepsi 0001-01-01 olup çakışabilir.
            migrationBuilder.Sql("""
                UPDATE "MealQrOffers"
                SET "OfferedOn" = ("CreatedAt" AT TIME ZONE 'Europe/Istanbul')::date,
                    "DiningHall" = 'Merkez Yemekhane',
                    "ExpiresAt" = ("MealDate" + TIME '14:30') AT TIME ZONE 'Europe/Istanbul';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_MealQrOffers_OfferedOn_SellerUserId",
                table: "MealQrOffers",
                columns: new[] { "OfferedOn", "SellerUserId" },
                unique: true,
                filter: "\"Status\" <> 'Cancelled'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MealQrOffers_OfferedOn_SellerUserId",
                table: "MealQrOffers");

            migrationBuilder.DropColumn(
                name: "MealPeriod",
                table: "MealQrOffers");

            migrationBuilder.DropColumn(
                name: "OfferedOn",
                table: "MealQrOffers");
        }
    }
}

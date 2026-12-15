using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TelefoncuStok.Data.Migrations
{
    /// <inheritdoc />
    public partial class DukkanlarVeGorseller : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DukkanId",
                table: "Urunler",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Gorsel",
                table: "Urunler",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DukkanAdi",
                table: "Siparisler",
                type: "TEXT",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "DukkanId",
                table: "Siparisler",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DukkanId",
                table: "Satislar",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "DukkanId",
                table: "Kullanicilar",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Dukkanlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Aciklama = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dukkanlar", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_DukkanId",
                table: "Urunler",
                column: "DukkanId");

            migrationBuilder.CreateIndex(
                name: "IX_Siparisler_DukkanId",
                table: "Siparisler",
                column: "DukkanId");

            migrationBuilder.CreateIndex(
                name: "IX_Satislar_DukkanId",
                table: "Satislar",
                column: "DukkanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Dukkanlar");

            migrationBuilder.DropIndex(
                name: "IX_Urunler_DukkanId",
                table: "Urunler");

            migrationBuilder.DropIndex(
                name: "IX_Siparisler_DukkanId",
                table: "Siparisler");

            migrationBuilder.DropIndex(
                name: "IX_Satislar_DukkanId",
                table: "Satislar");

            migrationBuilder.DropColumn(
                name: "DukkanId",
                table: "Urunler");

            migrationBuilder.DropColumn(
                name: "Gorsel",
                table: "Urunler");

            migrationBuilder.DropColumn(
                name: "DukkanAdi",
                table: "Siparisler");

            migrationBuilder.DropColumn(
                name: "DukkanId",
                table: "Siparisler");

            migrationBuilder.DropColumn(
                name: "DukkanId",
                table: "Satislar");

            migrationBuilder.DropColumn(
                name: "DukkanId",
                table: "Kullanicilar");
        }
    }
}

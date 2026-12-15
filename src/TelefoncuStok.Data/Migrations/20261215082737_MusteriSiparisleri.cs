using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TelefoncuStok.Data.Migrations
{
    /// <inheritdoc />
    public partial class MusteriSiparisleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SiparisId",
                table: "Satislar",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Siparisler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MusteriId = table.Column<int>(type: "INTEGER", nullable: false),
                    MusteriAdi = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Tarih = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Durum = table.Column<int>(type: "INTEGER", nullable: false),
                    TeslimatAdresi = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    Telefon = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    OdemeBilgisi = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Siparisler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SiparisKalemi",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SiparisId = table.Column<int>(type: "INTEGER", nullable: false),
                    UrunId = table.Column<int>(type: "INTEGER", nullable: true),
                    UrunAdi = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Adet = table.Column<int>(type: "INTEGER", nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SiparisKalemi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SiparisKalemi_Siparisler_SiparisId",
                        column: x => x.SiparisId,
                        principalTable: "Siparisler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Satislar_SiparisId",
                table: "Satislar",
                column: "SiparisId");

            migrationBuilder.CreateIndex(
                name: "IX_SiparisKalemi_SiparisId",
                table: "SiparisKalemi",
                column: "SiparisId");

            migrationBuilder.CreateIndex(
                name: "IX_Siparisler_MusteriId",
                table: "Siparisler",
                column: "MusteriId");

            migrationBuilder.CreateIndex(
                name: "IX_Siparisler_Tarih",
                table: "Siparisler",
                column: "Tarih");

            migrationBuilder.AddForeignKey(
                name: "FK_Satislar_Siparisler_SiparisId",
                table: "Satislar",
                column: "SiparisId",
                principalTable: "Siparisler",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Satislar_Siparisler_SiparisId",
                table: "Satislar");

            migrationBuilder.DropTable(
                name: "SiparisKalemi");

            migrationBuilder.DropTable(
                name: "Siparisler");

            migrationBuilder.DropIndex(
                name: "IX_Satislar_SiparisId",
                table: "Satislar");

            migrationBuilder.DropColumn(
                name: "SiparisId",
                table: "Satislar");
        }
    }
}

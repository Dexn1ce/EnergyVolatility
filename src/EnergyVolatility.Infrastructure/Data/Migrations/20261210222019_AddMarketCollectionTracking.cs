using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnergyVolatility.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketCollectionTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "last_trade_timestamp",
                table: "option_quotes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "collection_id",
                table: "market_snapshots",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "spot_quote_timestamp",
                table: "market_snapshots",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_market_snapshots_underlying_id_collection_id",
                table: "market_snapshots",
                columns: new[] { "underlying_id", "collection_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_market_snapshots_underlying_id_collection_id",
                table: "market_snapshots");

            migrationBuilder.DropColumn(
                name: "last_trade_timestamp",
                table: "option_quotes");

            migrationBuilder.DropColumn(
                name: "collection_id",
                table: "market_snapshots");

            migrationBuilder.DropColumn(
                name: "spot_quote_timestamp",
                table: "market_snapshots");
        }
    }
}

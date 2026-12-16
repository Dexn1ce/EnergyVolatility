using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EnergyVolatility.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "rate_curves",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    curve_date = table.Column<DateOnly>(type: "date", nullable: false),
                    currency = table.Column<string>(type: "text", nullable: false),
                    curve_type = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rate_curves", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "underlyings",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    symbol = table.Column<string>(type: "text", nullable: false),
                    company_name = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_underlyings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "rate_points",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    rate_curve_id = table.Column<long>(type: "bigint", nullable: false),
                    tenor = table.Column<string>(type: "text", nullable: false),
                    tenor_in_years = table.Column<double>(type: "double precision", nullable: false),
                    interest_rate = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rate_points", x => x.id);
                    table.ForeignKey(
                        name: "FK_rate_points_rate_curves_rate_curve_id",
                        column: x => x.rate_curve_id,
                        principalTable: "rate_curves",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "market_snapshots",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    underlying_id = table.Column<int>(type: "integer", nullable: false),
                    observation_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    underlying_price = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_market_snapshots", x => x.id);
                    table.ForeignKey(
                        name: "FK_market_snapshots_underlyings_underlying_id",
                        column: x => x.underlying_id,
                        principalTable: "underlyings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "option_contracts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    underlying_id = table.Column<int>(type: "integer", nullable: false),
                    contract_symbol = table.Column<string>(type: "text", nullable: false),
                    strike_price = table.Column<double>(type: "double precision", nullable: false),
                    expiration_date = table.Column<DateOnly>(type: "date", nullable: false),
                    option_type = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_option_contracts", x => x.id);
                    table.ForeignKey(
                        name: "FK_option_contracts_underlyings_underlying_id",
                        column: x => x.underlying_id,
                        principalTable: "underlyings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "volatility_surfaces",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    underlying_id = table.Column<int>(type: "integer", nullable: false),
                    valuation_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    interpolation_method = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_volatility_surfaces", x => x.id);
                    table.ForeignKey(
                        name: "FK_volatility_surfaces_underlyings_underlying_id",
                        column: x => x.underlying_id,
                        principalTable: "underlyings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "option_quotes",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    option_contract_id = table.Column<long>(type: "bigint", nullable: false),
                    market_snapshot_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bid_price = table.Column<double>(type: "double precision", nullable: true),
                    ask_price = table.Column<double>(type: "double precision", nullable: true),
                    last_price = table.Column<double>(type: "double precision", nullable: true),
                    volume = table.Column<long>(type: "bigint", nullable: true),
                    open_interest = table.Column<long>(type: "bigint", nullable: true),
                    market_implied_volatility = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_option_quotes", x => x.id);
                    table.ForeignKey(
                        name: "FK_option_quotes_market_snapshots_market_snapshot_id",
                        column: x => x.market_snapshot_id,
                        principalTable: "market_snapshots",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_option_quotes_option_contracts_option_contract_id",
                        column: x => x.option_contract_id,
                        principalTable: "option_contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "volatility_surface_points",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    volatility_surface_id = table.Column<long>(type: "bigint", nullable: false),
                    strike_price = table.Column<double>(type: "double precision", nullable: false),
                    expiration_date = table.Column<DateOnly>(type: "date", nullable: false),
                    time_to_maturity = table.Column<double>(type: "double precision", nullable: false),
                    moneyness = table.Column<double>(type: "double precision", nullable: false),
                    implied_volatility = table.Column<double>(type: "double precision", nullable: false),
                    total_variance = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_volatility_surface_points", x => x.id);
                    table.ForeignKey(
                        name: "FK_volatility_surface_points_volatility_surfaces_volatility_su~",
                        column: x => x.volatility_surface_id,
                        principalTable: "volatility_surfaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "implied_volatilities",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    option_quote_id = table.Column<long>(type: "bigint", nullable: false),
                    calculated_implied_volatility = table.Column<double>(type: "double precision", nullable: true),
                    market_option_price = table.Column<double>(type: "double precision", nullable: true),
                    model_option_price = table.Column<double>(type: "double precision", nullable: true),
                    risk_free_rate = table.Column<double>(type: "double precision", nullable: true),
                    dividend_yield = table.Column<double>(type: "double precision", nullable: true),
                    time_to_maturity = table.Column<double>(type: "double precision", nullable: true),
                    moneyness = table.Column<double>(type: "double precision", nullable: true),
                    pricing_error = table.Column<double>(type: "double precision", nullable: true),
                    calculation_status = table.Column<string>(type: "text", nullable: false),
                    failure_reason = table.Column<string>(type: "text", nullable: true),
                    calculation_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_implied_volatilities", x => x.id);
                    table.ForeignKey(
                        name: "FK_implied_volatilities_option_quotes_option_quote_id",
                        column: x => x.option_quote_id,
                        principalTable: "option_quotes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_implied_volatilities_option_quote_id",
                table: "implied_volatilities",
                column: "option_quote_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_market_snapshots_underlying_id_observation_timestamp",
                table: "market_snapshots",
                columns: new[] { "underlying_id", "observation_timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_option_contracts_contract_symbol",
                table: "option_contracts",
                column: "contract_symbol",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_option_contracts_underlying_id_expiration_date_strike_price",
                table: "option_contracts",
                columns: new[] { "underlying_id", "expiration_date", "strike_price" });

            migrationBuilder.CreateIndex(
                name: "IX_option_quotes_market_snapshot_id",
                table: "option_quotes",
                column: "market_snapshot_id");

            migrationBuilder.CreateIndex(
                name: "IX_option_quotes_option_contract_id_market_snapshot_id",
                table: "option_quotes",
                columns: new[] { "option_contract_id", "market_snapshot_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rate_curves_curve_date_currency_curve_type",
                table: "rate_curves",
                columns: new[] { "curve_date", "currency", "curve_type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rate_points_rate_curve_id_tenor",
                table: "rate_points",
                columns: new[] { "rate_curve_id", "tenor" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_underlyings_symbol",
                table: "underlyings",
                column: "symbol",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_volatility_surface_points_volatility_surface_id_strike_pric~",
                table: "volatility_surface_points",
                columns: new[] { "volatility_surface_id", "strike_price", "expiration_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_volatility_surfaces_underlying_id_valuation_timestamp_inter~",
                table: "volatility_surfaces",
                columns: new[] { "underlying_id", "valuation_timestamp", "interpolation_method" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "implied_volatilities");

            migrationBuilder.DropTable(
                name: "rate_points");

            migrationBuilder.DropTable(
                name: "volatility_surface_points");

            migrationBuilder.DropTable(
                name: "option_quotes");

            migrationBuilder.DropTable(
                name: "rate_curves");

            migrationBuilder.DropTable(
                name: "volatility_surfaces");

            migrationBuilder.DropTable(
                name: "market_snapshots");

            migrationBuilder.DropTable(
                name: "option_contracts");

            migrationBuilder.DropTable(
                name: "underlyings");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MLNetPrediction.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Predictions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PredictedStrengthMpa = table.Column<float>(type: "real", nullable: false),
                    Input_Cement = table.Column<float>(type: "real", nullable: false),
                    Input_BlastFurnaceSlag = table.Column<float>(type: "real", nullable: false),
                    Input_FlyAsh = table.Column<float>(type: "real", nullable: false),
                    Input_Water = table.Column<float>(type: "real", nullable: false),
                    Input_Superplasticizer = table.Column<float>(type: "real", nullable: false),
                    Input_CoarseAggregate = table.Column<float>(type: "real", nullable: false),
                    Input_FineAggregate = table.Column<float>(type: "real", nullable: false),
                    Input_Age = table.Column<float>(type: "real", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Predictions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Predictions_CreatedAtUtc_Id",
                table: "Predictions",
                columns: new[] { "CreatedAtUtc", "Id" },
                descending: new bool[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Predictions");
        }
    }
}

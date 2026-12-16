using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MOPS.SmartConcrete.Migrations
{
    /// <inheritdoc />
    // Doar tabelul OrderConstraint. Snapshot-ul era în urma modelului (ElementXProduct, PredictionNextWeek,
    // WeeklyProductConsumption, coloanele Notice2/Qtty2 din Delivery), iar acele diferențe au fost scoase
    // manual de aici ca să nu atingă tabelele existente din baza de date.
    public partial class AddOrderConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderConstraint",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OrderCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    State = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SourceMessage = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProposedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProposedTime = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProposedVolume = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Evidence = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResolvesConstraintId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastResponsibleMoment = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Warnings = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Mode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExtraProperties = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderConstraint", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderConstraint_Order_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Order",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderConstraint_OrderId",
                table: "OrderConstraint",
                column: "OrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderConstraint");
        }
    }
}

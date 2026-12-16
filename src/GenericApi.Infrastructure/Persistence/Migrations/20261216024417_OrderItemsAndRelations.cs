using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenericApi.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216024417_OrderItemsAndRelations : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Order_Product_ProductId",
            table: "Order");

        migrationBuilder.DropIndex(
            name: "IX_Order_ProductId",
            table: "Order");

        migrationBuilder.DropColumn(
            name: "ProductId",
            table: "Order");

        migrationBuilder.DropColumn(
            name: "Quantity",
            table: "Order");

        migrationBuilder.DropColumn(
            name: "UnitPrice",
            table: "Order");

        migrationBuilder.CreateTable(
            name: "OrderItem",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                OrderId = table.Column<int>(type: "int", nullable: false),
                ProductId = table.Column<int>(type: "int", nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OrderItem", x => x.Id);
                table.ForeignKey(
                    name: "FK_OrderItem_Order_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Order",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_OrderItem_Product_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Product",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_OrderItem_OrderId",
            table: "OrderItem",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_OrderItem_ProductId",
            table: "OrderItem",
            column: "ProductId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OrderItem");

        migrationBuilder.AddColumn<int>(
            name: "ProductId",
            table: "Order",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "Quantity",
            table: "Order",
            type: "int",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<decimal>(
            name: "UnitPrice",
            table: "Order",
            type: "decimal(18,2)",
            precision: 18,
            scale: 2,
            nullable: false,
            defaultValue: 0m);

        migrationBuilder.CreateIndex(
            name: "IX_Order_ProductId",
            table: "Order",
            column: "ProductId");

        migrationBuilder.AddForeignKey(
            name: "FK_Order_Product_ProductId",
            table: "Order",
            column: "ProductId",
            principalTable: "Product",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}

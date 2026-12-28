using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CoffeeBreak.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227224518_ModuloCoffeeBreak : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateSequence<int>(
            name: "OrderNumbers");

        migrationBuilder.CreateTable(
            name: "Brands",
            columns: table => new
            {
                BrandId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Brands", x => x.BrandId);
                table.ForeignKey(
                    name: "FK_Brands_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Brands_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Brands_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Categories", x => x.CategoryId);
                table.ForeignKey(
                    name: "FK_Categories_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Categories_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Categories_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "EventLocations",
            columns: table => new
            {
                EventLocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Complement = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                City = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                StateId = table.Column<int>(type: "int", nullable: false),
                CountryId = table.Column<int>(type: "int", nullable: false),
                MaxPeople = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EventLocations", x => x.EventLocationId);
                table.ForeignKey(
                    name: "FK_EventLocations_BusinessUnits_UnitId",
                    column: x => x.UnitId,
                    principalTable: "BusinessUnits",
                    principalColumn: "UnitId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EventLocations_Countries_CountryId",
                    column: x => x.CountryId,
                    principalTable: "Countries",
                    principalColumn: "CountryId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EventLocations_States_StateId",
                    column: x => x.StateId,
                    principalTable: "States",
                    principalColumn: "StateId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EventLocations_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EventLocations_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EventLocations_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Suppliers",
            columns: table => new
            {
                SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                LegalName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Cnpj = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Suppliers", x => x.SupplierId);
                table.ForeignKey(
                    name: "FK_Suppliers_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Suppliers_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Suppliers_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Approvers",
            columns: table => new
            {
                SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Approvers", x => new { x.SupplierId, x.UserId });
                table.ForeignKey(
                    name: "FK_Approvers_Suppliers_SupplierId",
                    column: x => x.SupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "SupplierId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Approvers_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Approvers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Orders",
            columns: table => new
            {
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                UnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TeamId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                EventLocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                EventDate = table.Column<DateOnly>(type: "date", nullable: true),
                EventStartTime = table.Column<TimeOnly>(type: "time(0)", nullable: true),
                QuantityOfPerson = table.Column<int>(type: "int", nullable: true),
                TotalAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                SubmittedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                CancellationReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CancelledAt = table.Column<DateTime>(type: "datetime", nullable: true),
                CancelledById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ClonedFromOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Orders", x => x.OrderId);
                table.ForeignKey(
                    name: "FK_Orders_BusinessUnits_UnitId",
                    column: x => x.UnitId,
                    principalTable: "BusinessUnits",
                    principalColumn: "UnitId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Orders_EventLocations_EventLocationId",
                    column: x => x.EventLocationId,
                    principalTable: "EventLocations",
                    principalColumn: "EventLocationId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Orders_Orders_ClonedFromOrderId",
                    column: x => x.ClonedFromOrderId,
                    principalTable: "Orders",
                    principalColumn: "OrderId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Orders_Suppliers_SupplierId",
                    column: x => x.SupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "SupplierId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Orders_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "TeamId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Orders_Users_CancelledById",
                    column: x => x.CancelledById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Orders_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Orders_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Orders_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BrandId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                QuantityPerPerson = table.Column<int>(type: "int", nullable: false),
                UnitOfMeasure = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                DeletedAt = table.Column<DateTime>(type: "datetime", nullable: true),
                DeletedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                IsDeleted = table.Column<bool>(type: "BIT", nullable: false),
                IsActive = table.Column<bool>(type: "BIT", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Products", x => x.ProductId);
                table.ForeignKey(
                    name: "FK_Products_Brands_BrandId",
                    column: x => x.BrandId,
                    principalTable: "Brands",
                    principalColumn: "BrandId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Products_Categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "Categories",
                    principalColumn: "CategoryId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Products_Suppliers_SupplierId",
                    column: x => x.SupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "SupplierId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Products_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Products_Users_DeletedById",
                    column: x => x.DeletedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Products_Users_UpdatedById",
                    column: x => x.UpdatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SupplierUnits",
            columns: table => new
            {
                SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UnitId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupplierUnits", x => new { x.SupplierId, x.UnitId });
                table.ForeignKey(
                    name: "FK_SupplierUnits_BusinessUnits_UnitId",
                    column: x => x.UnitId,
                    principalTable: "BusinessUnits",
                    principalColumn: "UnitId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SupplierUnits_Suppliers_SupplierId",
                    column: x => x.SupplierId,
                    principalTable: "Suppliers",
                    principalColumn: "SupplierId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_SupplierUnits_Users_CreatedById",
                    column: x => x.CreatedById,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "OrderApprovalHistory",
            columns: table => new
            {
                OrderApprovalHistoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Action = table.Column<int>(type: "int", nullable: false),
                FromStatus = table.Column<int>(type: "int", nullable: false),
                ToStatus = table.Column<int>(type: "int", nullable: false),
                ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                OccurredAt = table.Column<DateTime>(type: "datetime", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OrderApprovalHistory", x => x.OrderApprovalHistoryId);
                table.ForeignKey(
                    name: "FK_OrderApprovalHistory_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "OrderId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_OrderApprovalHistory_Users_ActorUserId",
                    column: x => x.ActorUserId,
                    principalTable: "Users",
                    principalColumn: "UserId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "OrderItems",
            columns: table => new
            {
                OrderItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                TotalPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                ProductName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                UnitOfMeasure = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OrderItems", x => x.OrderItemId);
                table.ForeignKey(
                    name: "FK_OrderItems_Orders_OrderId",
                    column: x => x.OrderId,
                    principalTable: "Orders",
                    principalColumn: "OrderId",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_OrderItems_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "ProductId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.InsertData(
            table: "Modules",
            columns: new[] { "ModuleId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "Description", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "Name", "UpdatedAt", "UpdatedById" },
            values: new object[] { new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, "Pedidos de coffee break para eventos.", 1, "local_cafe", true, false, "Coffee Break", null, null });

        migrationBuilder.InsertData(
            table: "SecurityActions",
            columns: new[] { "SecurityActionId", "Description", "Name" },
            values: new object[] { 6, "Aprovar ou rejeitar registros", "Approve" });

        migrationBuilder.InsertData(
            table: "Resources",
            columns: new[] { "ResourceId", "CreatedAt", "CreatedById", "DeletedAt", "DeletedById", "DisplayOrder", "Icon", "IsActive", "IsDeleted", "IsFeatureEnabled", "IsMenu", "ModuleId", "Name", "ParentId", "UpdatedAt", "UpdatedById", "Url" },
            values: new object[,]
            {
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 1, "receipt_long", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), "Pedidos", null, null, null, "/orders" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000019"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 2, "inventory_2", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), "Produtos", null, null, null, "/products" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000020"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 3, "store", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), "Fornecedores", null, null, null, "/suppliers" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000021"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 4, "place", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), "Locais de evento", null, null, null, "/event-locations" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000022"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 5, "sell", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), "Marcas", null, null, null, "/brands" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000023"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 6, "category", true, false, true, true, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), "Categorias", null, null, null, "/categories" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000024"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 7, "link", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), "Vínculos fornecedor–unidade", null, null, null, "/supplier-units" },
                { new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000025"), new DateTime(2026, 12, 27, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("da304dc7-e3fd-49e2-81c6-697a414ede45"), null, null, 8, "badge", true, false, true, false, new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"), "Usuários do fornecedor", null, null, null, "/supplier-users" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_Approvers_CreatedById",
            table: "Approvers",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Approvers_UserId",
            table: "Approvers",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Brands_CreatedById",
            table: "Brands",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Brands_DeletedById",
            table: "Brands",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Brands_Name",
            table: "Brands",
            column: "Name",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Brands_UpdatedById",
            table: "Brands",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_CreatedById",
            table: "Categories",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_DeletedById",
            table: "Categories",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_Name",
            table: "Categories",
            column: "Name",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_UpdatedById",
            table: "Categories",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_EventLocations_CountryId",
            table: "EventLocations",
            column: "CountryId");

        migrationBuilder.CreateIndex(
            name: "IX_EventLocations_CreatedById",
            table: "EventLocations",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_EventLocations_DeletedById",
            table: "EventLocations",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_EventLocations_StateId",
            table: "EventLocations",
            column: "StateId");

        migrationBuilder.CreateIndex(
            name: "IX_EventLocations_UnitId_Name",
            table: "EventLocations",
            columns: new[] { "UnitId", "Name" },
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_EventLocations_UpdatedById",
            table: "EventLocations",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_OrderApprovalHistory_ActorUserId",
            table: "OrderApprovalHistory",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_OrderApprovalHistory_OrderId_OccurredAt",
            table: "OrderApprovalHistory",
            columns: new[] { "OrderId", "OccurredAt" });

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_OrderId_ProductId",
            table: "OrderItems",
            columns: new[] { "OrderId", "ProductId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OrderItems_ProductId",
            table: "OrderItems",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_CancelledById",
            table: "Orders",
            column: "CancelledById");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_ClonedFromOrderId",
            table: "Orders",
            column: "ClonedFromOrderId");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_CreatedById_CreatedAt",
            table: "Orders",
            columns: new[] { "CreatedById", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_DeletedById",
            table: "Orders",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_EventLocationId",
            table: "Orders",
            column: "EventLocationId");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_Number",
            table: "Orders",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Orders_Status_UnitId",
            table: "Orders",
            columns: new[] { "Status", "UnitId" });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_SupplierId_Status",
            table: "Orders",
            columns: new[] { "SupplierId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_TeamId",
            table: "Orders",
            column: "TeamId");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_UnitId",
            table: "Orders",
            column: "UnitId");

        migrationBuilder.CreateIndex(
            name: "IX_Orders_UpdatedById",
            table: "Orders",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Products_BrandId",
            table: "Products",
            column: "BrandId");

        migrationBuilder.CreateIndex(
            name: "IX_Products_CategoryId",
            table: "Products",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Products_CreatedById",
            table: "Products",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Products_DeletedById",
            table: "Products",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Products_SupplierId_IsActive",
            table: "Products",
            columns: new[] { "SupplierId", "IsActive" });

        migrationBuilder.CreateIndex(
            name: "IX_Products_SupplierId_Name",
            table: "Products",
            columns: new[] { "SupplierId", "Name" },
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Products_UpdatedById",
            table: "Products",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Suppliers_Cnpj",
            table: "Suppliers",
            column: "Cnpj",
            unique: true,
            filter: "[IsDeleted] = 0");

        migrationBuilder.CreateIndex(
            name: "IX_Suppliers_CreatedById",
            table: "Suppliers",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_Suppliers_DeletedById",
            table: "Suppliers",
            column: "DeletedById");

        migrationBuilder.CreateIndex(
            name: "IX_Suppliers_UpdatedById",
            table: "Suppliers",
            column: "UpdatedById");

        migrationBuilder.CreateIndex(
            name: "IX_SupplierUnits_CreatedById",
            table: "SupplierUnits",
            column: "CreatedById");

        migrationBuilder.CreateIndex(
            name: "IX_SupplierUnits_UnitId",
            table: "SupplierUnits",
            column: "UnitId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Approvers");

        migrationBuilder.DropTable(
            name: "OrderApprovalHistory");

        migrationBuilder.DropTable(
            name: "OrderItems");

        migrationBuilder.DropTable(
            name: "SupplierUnits");

        migrationBuilder.DropTable(
            name: "Orders");

        migrationBuilder.DropTable(
            name: "Products");

        migrationBuilder.DropTable(
            name: "EventLocations");

        migrationBuilder.DropTable(
            name: "Brands");

        migrationBuilder.DropTable(
            name: "Categories");

        migrationBuilder.DropTable(
            name: "Suppliers");

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000018"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000019"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000020"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000021"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000022"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000023"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000024"));

        migrationBuilder.DeleteData(
            table: "Resources",
            keyColumn: "ResourceId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-524500000025"));

        migrationBuilder.DeleteData(
            table: "SecurityActions",
            keyColumn: "SecurityActionId",
            keyValue: 6);

        migrationBuilder.DeleteData(
            table: "Modules",
            keyColumn: "ModuleId",
            keyValue: new Guid("7a1f0c52-3b9d-4e6a-8c41-4d4f44550005"));

        migrationBuilder.DropSequence(
            name: "OrderNumbers");
    }
}

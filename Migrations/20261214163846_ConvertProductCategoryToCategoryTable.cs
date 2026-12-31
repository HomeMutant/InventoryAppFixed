using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventoryApp.Migrations
{
    public partial class ConvertProductCategoryToCategoryTable : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create Categories table first
            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),

                    Name = table.Column<string>(
                        type: "nvarchar(100)",
                        maxLength: 100,
                        nullable: false),

                    Description = table.Column<string>(
                        type: "nvarchar(255)",
                        maxLength: 255,
                        nullable: true),

                    CreatedAt = table.Column<DateTime>(
                        type: "datetime2",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            // 2. Create unique index for category names
            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                table: "Categories",
                column: "Name",
                unique: true);

            // 3. Add CategoryId as nullable temporarily
            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "Products",
                type: "int",
                nullable: true);

            // 4. Transfer existing distinct category names
            migrationBuilder.Sql(@"
                INSERT INTO Categories (Name, Description, CreatedAt)
                SELECT DISTINCT
                    p.Category,
                    NULL,
                    GETDATE()
                FROM Products p
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM Categories c
                    WHERE c.Name = p.Category
                );
            ");

            // 5. Assign CategoryId to existing products
            migrationBuilder.Sql(@"
                UPDATE Products
                SET CategoryId = Categories.Id
                FROM Products
                INNER JOIN Categories
                    ON Products.Category = Categories.Name;
            ");

            // 6. Make CategoryId mandatory
            migrationBuilder.AlterColumn<int>(
                name: "CategoryId",
                table: "Products",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 7. Create index for CategoryId
            migrationBuilder.CreateIndex(
                name: "IX_Products_CategoryId",
                table: "Products",
                column: "CategoryId");

            // 8. Add foreign key relationship
            migrationBuilder.AddForeignKey(
                name: "FK_Products_Categories_CategoryId",
                table: "Products",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 9. Remove old Category string column
            migrationBuilder.DropColumn(
                name: "Category",
                table: "Products");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // 1. Restore old Category string column
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Products",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            // 2. Restore category names to products
            migrationBuilder.Sql(@"
                UPDATE Products
                SET Category = Categories.Name
                FROM Products
                INNER JOIN Categories
                    ON Products.CategoryId = Categories.Id;
            ");

            // 3. Make old Category column mandatory
            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "Products",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // 4. Remove foreign key
            migrationBuilder.DropForeignKey(
                name: "FK_Products_Categories_CategoryId",
                table: "Products");

            // 5. Remove indexes
            migrationBuilder.DropIndex(
                name: "IX_Products_CategoryId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Categories_Name",
                table: "Categories");

            // 6. Remove CategoryId
            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "Products");

            // 7. Remove Categories table
            migrationBuilder.DropTable(
                name: "Categories");
        }
    }
}
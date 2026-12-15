using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Department_Kind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "Departments",
                type: "int",
                nullable: true);

            // تعليم الأقسام الحالية بالاسم مرة واحدة (بالهمزة وبدونها)؛ بعدها يُضبط النوع من صفحة الأقسام.
            // 2 = مركزي إداري (إدارة المشاريع، ومنها «التخطيط وإدارة المشاريع»، وإدارة التصميم)، 3 = مركزي جغرافي (التنسيق والارتباط)
            migrationBuilder.Sql(@"
UPDATE Departments SET Kind = 2
WHERE Name LIKE N'%إدارة المشاريع%' OR Name LIKE N'%ادارة المشاريع%'
   OR Name LIKE N'%إدارة التصميم%' OR Name LIKE N'%ادارة التصميم%';
UPDATE Departments SET Kind = 3
WHERE Kind IS NULL AND Name LIKE N'%التنسيق%' AND Name LIKE N'%الارتباط%';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Departments");
        }
    }
}

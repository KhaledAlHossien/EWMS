using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// مخططات مشاريع الأفرع الجغرافية (قرار المستخدم 2026-12-05): يرفعها قسم التنسيق والارتباط وحده كما وردت فتُسجَّل معتمدة،
    /// بلا مراجعة ولا CDA. بيانات فقط: يعيد كتابة وصف الصلاحيتين اللتين تغيّر حدّهما (المصدر AppPermissions).
    /// </summary>
    public partial class Study_Regional_Drawings : Migration
    {
        private const string CreateDrawing = "إضافة مخطط لمشروع من فرعه باسم قسمه؛ مخططات مشاريع الأفرع الجغرافية يرفعها قسم التنسيق والارتباط وحده كما وردت فتُسجَّل معتمدة";
        private const string OldCreateDrawing = "إضافة مخطط لمشروع من فرعه باسم قسمه";
        private const string EditVersion = "تعديل نسخة مخطط معماري من مخططات قسمه قبل اعتمادها (ونسخ مشاريع الأفرع الجغرافية المعتمدة عند رفعها ما دام المشروع جارياً)";
        private const string OldEditVersion = "تعديل نسخة مخطط معماري من مخططات قسمه قبل اعتمادها";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                UPDATE Permissions SET Description = N'{CreateDrawing}' WHERE Name = N'CreateStudyDrawing';
                UPDATE Permissions SET Description = N'{EditVersion}' WHERE Name = N'EditArchitecturalVersion';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                UPDATE Permissions SET Description = N'{OldCreateDrawing}' WHERE Name = N'CreateStudyDrawing';
                UPDATE Permissions SET Description = N'{OldEditVersion}' WHERE Name = N'EditArchitecturalVersion';
                """);
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// الطلب الشفهي (قرار المستخدم 2026-11-29): StudyRequests.IsVerbal، ورقم الطلب فريد للطلبات غير الشفهية فقط
    /// (الشفهية تشترك في XXX إلى أن يُسجَّل رقمها الرسمي). الطلبات الحالية كلها غير شفهية. ووصف EditStudyRequest يذكر تسجيل الرقم الرسمي.
    /// </summary>
    public partial class Study_Request_Verbal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudyRequests_RequestNumber",
                table: "StudyRequests");

            migrationBuilder.AddColumn<bool>(
                name: "IsVerbal",
                table: "StudyRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_StudyRequests_RequestNumber",
                table: "StudyRequests",
                column: "RequestNumber",
                unique: true,
                filter: "[IsVerbal] = 0");

            migrationBuilder.Sql(@"
UPDATE Permissions SET Description = N'تعديل طلب تجهيز دراسة وتسجيله نهائياً (المسودة أو المرفوض، في فرعه)، وتسجيل الرقم الرسمي لطلب شفهي في أي مرحلة ما لم يُلغَ'
WHERE Name = N'EditStudyRequest';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudyRequests_RequestNumber",
                table: "StudyRequests");

            // الطلبات الشفهية تشترك في XXX: رقم مميّز لكل منها قبل عودة الفهرس الفريد غير المشروط
            migrationBuilder.Sql("UPDATE StudyRequests SET RequestNumber = CONCAT(N'XXX-', Id) WHERE IsVerbal = 1;");

            migrationBuilder.DropColumn(
                name: "IsVerbal",
                table: "StudyRequests");

            migrationBuilder.CreateIndex(
                name: "IX_StudyRequests_RequestNumber",
                table: "StudyRequests",
                column: "RequestNumber",
                unique: true);

            migrationBuilder.Sql(@"
UPDATE Permissions SET Description = N'تعديل طلب تجهيز دراسة وتسجيله نهائياً (المسودة أو المرفوض، في فرعه)'
WHERE Name = N'EditStudyRequest';");
        }
    }
}

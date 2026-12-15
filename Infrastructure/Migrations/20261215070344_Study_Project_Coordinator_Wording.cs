using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Study_Project_Coordinator_Wording : Migration
    {
        /// <inheritdoc />
        // نص فقط (طلب الواجهة 2026-12-15): «مدير المشروع» → «منسق المشروع» في وصف الصلاحية المحفوظ في القاعدة
        // (البذّار يضيف الصلاحيات الناقصة ولا يحدّث أوصافها). «مدير المشاريع» منصب آخر ولا يتغير.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"UPDATE Permissions SET Description = N'رؤية مشاريع فرعه كاملة: كل المراحل والمهام والمخطط الزمني والفريق والمرفقات والتواقيع وسجل النشاط (بلاها يرى ما يخص قسمه ومكتبه فقط؛ ومنسق المشروع يرى مشروعه كاملاً)' WHERE Name = N'ViewFullStudyProject';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"UPDATE Permissions SET Description = N'رؤية مشاريع فرعه كاملة: كل المراحل والمهام والمخطط الزمني والفريق والمرفقات والتواقيع وسجل النشاط (بلاها يرى ما يخص قسمه ومكتبه فقط؛ ومدير المشروع يرى مشروعه كاملاً)' WHERE Name = N'ViewFullStudyProject';");
        }
    }
}

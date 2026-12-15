using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Study_Execution_Schedule_Wording : Migration
    {
        /// <inheritdoc />
        // نص فقط (طلب الواجهة 2026-12-15): «مخطط التنفيذ الزمني» → «الجدول الزمني لتنفيذ المشروع» في أوصاف الصلاحيات المحفوظة
        // (البذّار يضيف الصلاحيات الناقصة ولا يحدّث أوصافها). الأوصاف = نصوص AppPermissions كما هي.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
UPDATE Permissions SET Description = N'التوقيع بصفة إدارة التصميم في اعتماد المخططات الأولي، وأولاً على الجدول الزمني لتنفيذ المشروع لمشاريع المركزية (مشاريع فرعه)' WHERE Name = N'SignStudyAsDesignManagement';
UPDATE Permissions SET Description = N'التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي، واعتماد خطوة ضبط الجودة في المشروع بتوقيعه (ثم يوقّعها رئيس الفرع) أو إعادته إلى الأقسام، وأولاً على الجدول الزمني لتنفيذ المشروع لمشاريع الأفرع الجغرافية (مشاريع فرعه، لقسم ضبط الجودة)' WHERE Name = N'SignStudyAsQualityControl';
UPDATE Permissions SET Description = N'التوقيع بصفة إدارة المشاريع على الجدول الزمني لتنفيذ المشروع، قبل رئيس الفرع في المسارين (مشاريع فرعه)' WHERE Name = N'SignStudyAsProjectManagement';
UPDATE Permissions SET Description = N'التوقيع بصفة التنسيق والارتباط في مشاريع الأفرع الجغرافية: على الجدول الزمني لتنفيذ المشروع بعد ضبط الجودة (مشاريع فرعه)' WHERE Name = N'SignStudyAsCoordination';
UPDATE Permissions SET Description = N'رفع الجدول الزمني لتنفيذ مشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتبدأ تواقيع اعتماده ثم الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)' WHERE Name = N'UploadStudyExecutionSchedule';
UPDATE Permissions SET Description = N'الطباعة والأرشفة: عرض مخططات المشروع وملفاتها وطباعتها بعد اعتماد الجدول الزمني لتنفيذ المشروع، وتأكيد الخطوة ليصير المشروع بانتظار تأكيد تسليمه (مشاريع فرعه — لمكتب الطباعة والأرشفة)' WHERE Name = N'ArchiveStudyProjectDrawings';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
UPDATE Permissions SET Description = N'التوقيع بصفة إدارة التصميم في اعتماد المخططات الأولي، وأولاً على مخطط التنفيذ الزمني لمشاريع المركزية (مشاريع فرعه)' WHERE Name = N'SignStudyAsDesignManagement';
UPDATE Permissions SET Description = N'التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي، واعتماد خطوة ضبط الجودة في المشروع بتوقيعه (ثم يوقّعها رئيس الفرع) أو إعادته إلى الأقسام، وأولاً على مخطط التنفيذ الزمني لمشاريع الأفرع الجغرافية (مشاريع فرعه، لقسم ضبط الجودة)' WHERE Name = N'SignStudyAsQualityControl';
UPDATE Permissions SET Description = N'التوقيع بصفة إدارة المشاريع على مخطط التنفيذ الزمني، قبل رئيس الفرع في المسارين (مشاريع فرعه)' WHERE Name = N'SignStudyAsProjectManagement';
UPDATE Permissions SET Description = N'التوقيع بصفة التنسيق والارتباط في مشاريع الأفرع الجغرافية: على مخطط التنفيذ الزمني بعد ضبط الجودة (مشاريع فرعه)' WHERE Name = N'SignStudyAsCoordination';
UPDATE Permissions SET Description = N'رفع مخطط التنفيذ الزمني لمشروع (ملف PDF، وملف XML اختياري من Primavera P6 أو MS Project للعرض التفاعلي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتبدأ تواقيع اعتماده ثم الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)' WHERE Name = N'UploadStudyExecutionSchedule';
UPDATE Permissions SET Description = N'الطباعة والأرشفة: عرض مخططات المشروع وملفاتها وطباعتها بعد اعتماد مخطط التنفيذ الزمني، وتأكيد الخطوة ليصير المشروع بانتظار تأكيد تسليمه (مشاريع فرعه — لمكتب الطباعة والأرشفة)' WHERE Name = N'ArchiveStudyProjectDrawings';");
        }
    }
}

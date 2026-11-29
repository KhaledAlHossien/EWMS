using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// دراسة الفرع الجغرافي بالسلسلة كاملة (قرار المستخدم 2026-11-29): الطلب ← التكليف ← الرد ← معاملة الديوان ← أمر البدء ← المشروع،
    /// يعبّئها قسم التنسيق والارتباط نيابةً عن الفرع، بدل الإحالة المباشرة من الطلب إلى المشروع. بيانات فقط:
    /// الأدوار التي كانت تحيل تُمنح صلاحيات السلسلة التي يحتاجها التنسيق والارتباط، ثم تُحذف صلاحية الإحالة (ومنحها بالتتابع)،
    /// وتُحدَّث أوصاف الصلاحيات التي صار لها قيد في المسار الجغرافي.
    /// </summary>
    public partial class Study_Regional_Full_Chain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DECLARE @chain TABLE (Name nvarchar(100));
                INSERT INTO @chain VALUES
                 (N'ViewStudyAssignments'), (N'CreateStudyAssignment'), (N'EditStudyAssignment'), (N'DeleteStudyAssignment'),
                 (N'ViewStudyResponses'), (N'CreateStudyResponse'), (N'EditStudyResponse'), (N'DeleteStudyResponse'),
                 (N'SignStudyAsFollowingDepartment'), (N'ViewStudyDiwanTransactions'),
                 (N'ViewStudyStartOrders'), (N'CreateStudyStartOrder'), (N'EditStudyStartOrder'), (N'DeleteStudyStartOrder'),
                 (N'CreateStudyProject');
                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions s ON s.Id = rp.PermissionId AND s.Name = N'CreateRegionalStudyProject'
                JOIN Permissions t ON t.Name IN (SELECT Name FROM @chain)
                WHERE NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);

                DELETE FROM Permissions WHERE Name = N'CreateRegionalStudyProject';

                UPDATE Permissions SET Description = N'إصدار تكليف داخلي IPA لطلب معتمد في فرعه (تكليف دراسة الفرع الجغرافي لموظفي التنسيق والارتباط، وهو قسمه المتابع)' WHERE Name = N'CreateStudyAssignment';
                UPDATE Permissions SET Description = N'تعديل تكليف داخلي وإرساله للاعتماد (المسودة أو المرفوض، في فرعه؛ تكليف الفرع الجغرافي لموظفي قسمه المتابع)' WHERE Name = N'EditStudyAssignment';
                UPDATE Permissions SET Description = N'حذف تكليف داخلي ما زال مسودة (في فرعه؛ تكليف الفرع الجغرافي لموظفي قسمه المتابع)' WHERE Name = N'DeleteStudyAssignment';
                UPDATE Permissions SET Description = N'إصدار أمر بدء دراسة PIO من معاملة ديوان معتمدة بقرار موافقة مركزي (في فرعه؛ أمر بدء الفرع الجغرافي لموظفي التنسيق والارتباط)' WHERE Name = N'CreateStudyStartOrder';
                UPDATE Permissions SET Description = N'تعديل أمر بدء الدراسة وإرساله للاعتماد (المسودة أو المرفوض، في فرعه؛ أمر بدء الفرع الجغرافي لموظفي التنسيق والارتباط)' WHERE Name = N'EditStudyStartOrder';
                UPDATE Permissions SET Description = N'حذف أمر بدء ما زال مسودة (في فرعه؛ أمر بدء الفرع الجغرافي لموظفي التنسيق والارتباط)' WHERE Name = N'DeleteStudyStartOrder';
                UPDATE Permissions SET Description = N'إنشاء مشروع من أمر بدء معتمد في فرعه (مشروع الفرع الجغرافي لموظفي التنسيق والارتباط)' WHERE Name = N'CreateStudyProject';
                """);
        }

        /// <summary>
        /// يعيد صلاحية الإحالة ويمنحها لمن يوقّع بصفة التنسيق والارتباط، ويعيد الأوصاف. صلاحيات السلسلة الممنوحة تبقى
        /// (لا يُعرف أيها كان قبل الترحيل).
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM Permissions WHERE Name = N'CreateRegionalStudyProject')
                    INSERT INTO Permissions (Name, Description)
                    VALUES (N'CreateRegionalStudyProject', N'إحالة طلب دراسة معتمد لفرع جغرافي إلى فرعه: إنشاء مشروع التنسيق والمتابعة وتوليد كوده (طلبات فرعه)');
                INSERT INTO RolePermissions (RoleId, PermissionId)
                SELECT DISTINCT rp.RoleId, t.Id
                FROM RolePermissions rp
                JOIN Permissions s ON s.Id = rp.PermissionId AND s.Name = N'SignStudyAsCoordination'
                JOIN Permissions t ON t.Name = N'CreateRegionalStudyProject'
                WHERE NOT EXISTS (SELECT 1 FROM RolePermissions x WHERE x.RoleId = rp.RoleId AND x.PermissionId = t.Id);

                UPDATE Permissions SET Description = N'إصدار تكليف داخلي IPA لطلب معتمد في فرعه' WHERE Name = N'CreateStudyAssignment';
                UPDATE Permissions SET Description = N'تعديل تكليف داخلي وإرساله للاعتماد (المسودة أو المرفوض، في فرعه)' WHERE Name = N'EditStudyAssignment';
                UPDATE Permissions SET Description = N'حذف تكليف داخلي ما زال مسودة (في فرعه)' WHERE Name = N'DeleteStudyAssignment';
                UPDATE Permissions SET Description = N'إصدار أمر بدء دراسة PIO من معاملة ديوان معتمدة بقرار موافقة مركزي (في فرعه)' WHERE Name = N'CreateStudyStartOrder';
                UPDATE Permissions SET Description = N'تعديل أمر بدء الدراسة وإرساله للاعتماد (المسودة أو المرفوض، في فرعه)' WHERE Name = N'EditStudyStartOrder';
                UPDATE Permissions SET Description = N'حذف أمر بدء ما زال مسودة (في فرعه)' WHERE Name = N'DeleteStudyStartOrder';
                UPDATE Permissions SET Description = N'إنشاء مشروع من أمر بدء معتمد في فرعه' WHERE Name = N'CreateStudyProject';
                """);
        }
    }
}

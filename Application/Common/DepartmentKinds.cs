using Domain.Enums.Organization;

namespace Application.Common
{
    /// <summary>المصدر الوحيد لأسماء أنواع الأقسام وفحوصها وقراءة فلترها (DepartmentKind)</summary>
    public static class DepartmentKinds
    {
        public const string GeneralName = "عام";

        public static string Name(DepartmentKind? kind) => kind switch
        {
            DepartmentKind.Central => "مركزي",
            DepartmentKind.CentralAdministrative => "مركزي إداري",
            DepartmentKind.CentralGeographic => "مركزي جغرافي",
            DepartmentKind.Geographic => "جغرافي",
            DepartmentKind.GeographicAdministrative => "جغرافي إداري",
            _ => GeneralName
        };

        public static bool IsValid(DepartmentKind? kind) => kind == null || Enum.IsDefined(kind.Value);

        /// <summary>القسم المختص في أمر بدء الدراسة المركزية: إدارة المشاريع أو إدارة التصميم</summary>
        public static bool CanBeCentralCompetent(DepartmentKind? kind) => kind == DepartmentKind.CentralAdministrative;

        public const string CentralCompetentOnly =
            "القسم المختص في أمر البدء يجب أن يكون قسماً «مركزياً إدارياً» (إدارة المشاريع أو إدارة التصميم)";

        public const string InvalidKind = "نوع القسم غير صالح";

        public const string CoordinationInUse =
            "لا يمكن تغيير نوع هذا القسم: يتابع دراسات فروع جغرافية جارية بصفته قسم التنسيق والارتباط. أنهِ تلك الدراسات أو ألغها أولاً";

        /// <summary>
        /// فلتر GetAll: «2,3» = النوعان؛ 0 = العام (بلا نوع). فارغ = null = كل الأقسام.
        /// قيمة غير معروفة → ArgumentException (400) برسالة عربية.
        /// </summary>
        public static HashSet<int>? ParseFilter(string? kinds)
        {
            if (string.IsNullOrWhiteSpace(kinds)) return null;
            var result = new HashSet<int>();
            foreach (var part in kinds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!int.TryParse(part, out var value) || (value != 0 && !Enum.IsDefined((DepartmentKind)value)))
                    throw new ArgumentException($"نوع القسم «{part}» غير معروف في الفلتر");
                result.Add(value);
            }
            return result;
        }

        public static bool Matches(DepartmentKind? kind, HashSet<int>? filter) =>
            filter == null || filter.Contains(kind == null ? 0 : (int)kind.Value);
    }
}

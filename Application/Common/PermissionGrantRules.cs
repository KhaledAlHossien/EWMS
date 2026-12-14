namespace Application.Common
{
    /// <summary>
    /// منع تصعيد الصلاحيات (اختبار الاختراق PT-01، 2026-12-14): من ليس مدير النظام لا يمنح إلا صلاحيات يملكها هو.
    /// تُطبَّق على إنشاء الدور وتعديله (الصلاحيات المضافة فقط)، وعلى إسناد دور لمستخدم، وعلى تعيين كلمة مرور
    /// لمستخدم (وإلا استولى على حساب أوسع منه). قبلها كان رئيس فرع يملك إدارة الأدوار يمنح نفسه أي صلاحية.
    /// </summary>
    public static class PermissionGrantRules
    {
        public const string GrantMessage = "لا يمكنك منح صلاحيات لا تملكها أنت";
        public const string AssignMessage = "لا يمكنك إسناد دور فيه صلاحيات لا تملكها أنت";
        public const string PasswordMessage = "لا يمكنك تعيين كلمة مرور لمستخدم يملك صلاحيات لا تملكها أنت";

        private const int Shown = 3;

        // AppPermissions.All فيها أسماء مكررة (أجهزة الصيانة): الأول يُعتمد، ولا يُرمى هنا (كان يُسقط الصنف كله)
        private static readonly IReadOnlyDictionary<string, string> Descriptions = AppPermissions.All
            .GroupBy(p => p.Name)
            .ToDictionary(g => g.Key, g => g.First().Description);

        /// <summary>ما في granted ولا يملكه صاحب mine (مرتّباً بلا تكرار)</summary>
        public static IReadOnlyList<string> Beyond(IReadOnlySet<string> mine, IEnumerable<string> granted) =>
            granted.Where(p => !mine.Contains(p)).Distinct().Order(StringComparer.Ordinal).ToList();

        /// <summary>يرمي UnauthorizedAccessException (= 403) إن كان في granted ما لا يملكه صاحب mine</summary>
        public static void EnsureWithin(IReadOnlySet<string> mine, IEnumerable<string> granted, string message)
        {
            var beyond = Beyond(mine, granted);
            if (beyond.Count > 0)
                throw new UnauthorizedAccessException(Message(message, beyond));
        }

        public static string Message(string message, IReadOnlyList<string> beyond)
        {
            var names = beyond.Take(Shown).Select(p => Descriptions.TryGetValue(p, out var d) ? d : p);
            var rest = beyond.Count > Shown ? $"، و{beyond.Count - Shown} غيرها" : "";
            return $"{message}: {string.Join("؛ ", names)}{rest}";
        }
    }
}

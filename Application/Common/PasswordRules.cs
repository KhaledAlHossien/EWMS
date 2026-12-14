namespace Application.Common
{
    /// <summary>
    /// سياسة كلمة المرور (قرار المستخدم 2026-10-13): 8 أحرف على الأقل، فيها حرف ورقم، ولا تساوي البريد ولا جزأه الأول.
    /// تُطبَّق عند تعيين أي كلمة مرور: إنشاء موظف، تعيينها عند التعديل، تغيير الموظف كلمته بنفسه، التسجيل القديم، وأول مدير.
    /// كلمات المرور القائمة لا تُفحص (محفوظة مشفّرة). الواجهة تطابقها في core/utils/password.ts — عدّلهما معاً.
    /// </summary>
    public static class PasswordRules
    {
        public const int MinLength = 8;

        /// <summary>سبب رفض كلمة المرور بالعربية، أو null إن كانت مقبولة</summary>
        public static string? Problem(string? password, string? email = null)
        {
            if (string.IsNullOrEmpty(password)) return "كلمة المرور مطلوبة";
            if (password.Length < MinLength) return $"كلمة المرور {MinLength} أحرف على الأقل";
            if (!password.Any(char.IsLetter)) return "كلمة المرور يجب أن تحتوي حرفاً واحداً على الأقل";
            if (!password.Any(char.IsDigit)) return "كلمة المرور يجب أن تحتوي رقماً واحداً على الأقل";
            var address = email?.Trim() ?? string.Empty;
            if (address.Length > 0
                && (string.Equals(password, address, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(password, address.Split('@')[0], StringComparison.OrdinalIgnoreCase)))
                return "كلمة المرور لا يجوز أن تكون البريد الإلكتروني أو جزأه الأول";
            return null;
        }
    }
}

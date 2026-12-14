namespace Application.Common
{
    /// <summary>
    /// الحماية من تخمين كلمات المرور (قرار المستخدم 2026-10-13): قفل الحساب 15 دقيقة بعد 5 محاولات خاطئة متتالية،
    /// و20 محاولة في الدقيقة لكل جهاز (عنوان IP) على طلبات الدخول وتغيير كلمة المرور.
    /// </summary>
    public static class LoginRules
    {
        public const int MaxFailedAttempts = 5;
        public const int LockoutMinutes = 15;
        public const int AttemptsPerDevicePerMinute = 20;
        public const string RateLimitPolicy = "login";

        public const string InvalidCredentials = "البريد أو كلمة المرور غير صحيحة";
        public const string TooManyFromDevice = "محاولات كثيرة من هذا الجهاز، انتظر دقيقة ثم أعد المحاولة.";

        public static string LockedMessage(DateTime lockedUntilUtc)
        {
            var minutes = Math.Max(1, (int)Math.Ceiling((lockedUntilUtc - DateTime.UtcNow).TotalMinutes));
            var text = minutes switch { 1 => "دقيقة", 2 => "دقيقتين", <= 10 => $"{minutes} دقائق", _ => $"{minutes} دقيقة" };
            return $"أُوقف الدخول إلى هذا الحساب مؤقتاً بسبب محاولات خاطئة متكررة. حاول بعد {text}.";
        }
    }
}

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// غيّر مستخدم آخر السجل نفسه فلم يُحفظ شيء. رسالة للمستخدم (400) كغيرها، والعمل الذي يصح على النسخة الجديدة كما صح على
    /// القديمة (توقيعان أو تقييم عرضين في اللحظة نفسها) يُعاد في ISupervisionRetry.
    /// </summary>
    public class SupervisionConflictException : InvalidOperationException
    {
        /// <summary>ما فتحه المستخدم أقدم مما في القاعدة: لا تنفع إعادة المحاولة حتى يرى الجديد</summary>
        public bool IsStale { get; }

        public SupervisionConflictException(string message, bool isStale = false) : base(message) => IsStale = isStale;
    }
}

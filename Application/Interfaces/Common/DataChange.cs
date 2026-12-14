namespace Application.Interfaces.Common
{
    /// <param name="Topics">المجالات التي تغيّرت (DataChangeTopics)</param>
    /// <param name="Keys">
    /// مفاتيح «Type:Id» للسجلات المتغيّرة وأسلافها في مجالها (مهمة ← مرحلتها ← مشروعها ← …)، كي تعيد صفحة التفاصيل
    /// التحميل حين يخص التغيير سجلها فقط. null = غير معروفة كلها (دفعة كبيرة): كل صفحة في المجال تعيد التحميل.
    /// </param>
    /// <param name="Origin">معرّف تبويب الواجهة الذي أحدث التغيير (ترويسة X-Client-Id) كي لا يعيد التحميل مرتين، أو null</param>
    public sealed record DataChange(IReadOnlyCollection<string> Topics, IReadOnlyCollection<string>? Keys, string? Origin);
}

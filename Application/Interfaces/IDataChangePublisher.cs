namespace Application.Interfaces
{
    /// <summary>
    /// بثّ «تغيّرت البيانات» لحظياً (التنفيذ في طبقة API عبر SignalR) كي تعيد الصفحات المفتوحة تحميل ما يخصّها.
    /// لا يحمل أي بيانات: أسماء المجالات ومفاتيح السجلات فقط، والصفحة تعيد القراءة من الـ API بصلاحيات صاحبها.
    /// فشله لا يُفشل العملية الأصلية (البيانات محفوظة أصلاً).
    /// </summary>
    public interface IDataChangePublisher
    {
        Task PublishAsync(DataChange change);
    }

    /// <param name="Topics">المجالات التي تغيّرت (DataChangeTopics)</param>
    /// <param name="Keys">
    /// مفاتيح «Type:Id» للسجلات المتغيّرة وأسلافها في مجالها (مهمة ← مرحلتها ← مشروعها ← …)، كي تعيد صفحة التفاصيل
    /// التحميل حين يخص التغيير سجلها فقط. null = غير معروفة كلها (دفعة كبيرة): كل صفحة في المجال تعيد التحميل.
    /// </param>
    /// <param name="Origin">معرّف تبويب الواجهة الذي أحدث التغيير (ترويسة X-Client-Id) كي لا يعيد التحميل مرتين، أو null</param>
    public sealed record DataChange(IReadOnlyCollection<string> Topics, IReadOnlyCollection<string>? Keys, string? Origin);
}

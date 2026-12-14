namespace Application.Interfaces.Common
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
}

namespace Application.Interfaces.Common
{
    /// <summary>صيانة المخزن من خدمة الخلفية</summary>
    public interface IFileStoreSweeper
    {
        /// <summary>
        /// يحذف من المجلد الملفات التي لا يشير إليها أي سجل (حُذف سجلها بالحذف المتسلسل، أو فشل حفظه) بعد مهلة أمان،
        /// ثم يعيد عدد المحذوف. لا يفعل شيئاً في وضع Database أو إن لم يحن موعده.
        /// </summary>
        Task<int> SweepAsync(CancellationToken ct = default);
    }
}

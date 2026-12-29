namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// عمل يلمس سجلاً يشترك فيه غيره (الوثيقة مع كل توقيع، وعملية التعاقد مع كل عرض): إن سبقه غيره في اللحظة نفسها يُنسى ما حُمّل
    /// ويُعاد العمل كله على النسخة الجديدة بعد مهلة عشوائية قصيرة، فلا يُردّ مستخدم لم يخطئ. من فتح نسخة قديمة يُردّ فوراً.
    /// </summary>
    public interface ISupervisionRetry
    {
        /// <param name="work">يحمّل ما يحتاجه من جديد في كل مرة</param>
        Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken ct = default);
    }
}

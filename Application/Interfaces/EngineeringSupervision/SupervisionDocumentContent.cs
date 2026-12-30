namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>ما في وثيقة إلكترونية من تفاصيل، بأعداده: لفحص اكتمالها قبل إرسالها للتوقيع</summary>
    /// <param name="Inspected">فحوص تقرير الجودة وملاحظاته ومتابعاته</param>
    /// <param name="SurveyedLines">بنود الحصر التي كُتبت كمية المساحة لها</param>
    /// <param name="MissingScores">بنود التقييم المعمول بها التي لم تُعطَ علامة</param>
    /// <param name="SourceArchived">أُرشف ما تقوم عليه: قرار اللجنة لمحضر الاستلام أو الفض، وتقرير الكميات لمطابقة الكشوف، ومحضر الجلسة المالية لكتاب الترسية، وأمر التغيير لملحقه</param>
    /// <param name="DeadlineOver">إنذار انتهت مهلته قبل إرساله</param>
    /// <param name="Session">محضر جلسة فض وحده</param>
    /// <param name="Award">كتاب الترسية وحده</param>
    public sealed record SupervisionDocumentContent(int Inspected, int SurveyedLines, int MaterialLines, int PriceLines, int MissingScores,
        bool SourceArchived, bool HasSummary, bool DeadlineOver, SupervisionSessionContent? Session = null, SupervisionAwardContent? Award = null);
}

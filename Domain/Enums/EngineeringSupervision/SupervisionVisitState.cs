namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>أين وصلت الزيارة — تُحسب من حالة وثيقتها وموعدها ونتائجها ولا تُحفظ</summary>
    public enum SupervisionVisitState
    {
        /// <summary>مخططة لم يحن موعدها</summary>
        Planned = 1,
        /// <summary>حلّ موعدها ولم تُدخل نتائجها</summary>
        AwaitingResults = 2,
        /// <summary>أُدخلت نتائجها وتنتظر الصورة الموقّعة والأرشفة</summary>
        AwaitingArchive = 3,
        Archived = 4,
        Cancelled = 5
    }
}

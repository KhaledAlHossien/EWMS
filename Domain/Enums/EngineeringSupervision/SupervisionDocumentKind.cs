namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>
    /// نوع الوثيقة = نموذجها الورقي. القيم لا يُعاد ترقيمها، والمحجوز منها ينتظر نموذجه أو مرحلته: 6 الكشف المالي ST_01،
    /// 20–24 أمر التغيير والأيام المبررة والإنذار والغرامة والتقييم، 40–48 وثائق الاستلام PC، 60–64 وثائق التعاقد.
    /// </summary>
    public enum SupervisionDocumentKind
    {
        ExecutionCommittee = 1,   // P_01 قرار تشكيل لجنة التنفيذ
        SiteReceipt = 2,          // P_02_01 استلام الموقع من الجهة المالكة
        Commencement = 3,         // P_02_02 تسليم الموقع للمقاول وأمر المباشرة
        FieldVisit = 4,           // P_03 تقرير زيارة ميدانية
        QuantityReport = 5,       // P_04 محضر حصر الكميات
        MaterialReport = 7,       // P_05 مطابقة مواد المستودع
        EndOfWorks = 8,           // P_06 كتاب انتهاء الأعمال
        AreaBook = 9,             // F_01 دفتر المساحة (أرشفة: لا نموذج له بعد)
        DailyReport = 10,         // التقرير اليومي (أرشفة)
        MeetingMinutes = 11,      // محضر اجتماع (أرشفة)
        OtherPaper = 12           // كتاب أو وثيقة أخرى (أرشفة)
    }
}

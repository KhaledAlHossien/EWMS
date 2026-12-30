namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>موعد يُعدّ له تنازلياً في لوحة التعاقد (يُحسب ولا يُخزَّن)</summary>
    public enum SupervisionDeadlineKind
    {
        BidsOpening = 1,         // نهاية التقديم وفتح المظاريف
        ObjectionEnd = 2,        // نهاية مهلة الاعتراض
        WinnerDeadline = 3,      // مهلة الفائز لتقديم التأمين النهائي وتوقيع العقد
        OffersValidity = 4,      // نهاية التزام العارضين بعروضهم
        CommitteeValidity = 5,   // نهاية مدة عمل لجنة الفض
        GuaranteeExpiry = 6,     // انتهاء كفالة محجوزة
        WarningEnd = 7           // نهاية مهلة إنذار مقاول
    }
}

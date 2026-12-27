namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>حالة الوثيقة. القيمتان 2 «بانتظار التواقيع» و4 «مرفوضة» محجوزتان لوثائق الاستلام الموقّعة إلكترونياً (المرحلة 3)</summary>
    public enum SupervisionDocumentStatus
    {
        Draft = 1,        // مسودة: تُعدَّل وتُحذف
        Archived = 3,     // مؤرشفة: رُفعت صورتها الموقّعة وثُبّت أثرها، فلا تُعدَّل حتى تُعاد إلى مسودة بسبب
        Cancelled = 5     // ملغاة بسبب (زيارة لم تتم)
    }
}

namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>
    /// حالة العقد. الإعداد والتوقيع والتصديق والإلغاء والفسخ إجراءات عليه؛ و4 و5 من أرشفة أمر المباشرة وكتاب الانتهاء، و6 و7 من
    /// محاضر الاستلام (المرحلة 3). القيم لا يُعاد ترقيمها.
    /// </summary>
    public enum SupervisionContractStatus
    {
        Preparing = 1,               // قيد الإعداد
        AwaitingCertification = 2,   // موقّع بانتظار التصديق
        AwaitingCommencement = 3,    // مصدَّق بانتظار المباشرة
        Running = 4,                 // قيد التنفيذ
        WorksEnded = 5,              // انتهت الأعمال
        ProvisionallyAccepted = 6,   // مستلم مؤقتاً (ضمان)
        FinallyAccepted = 7,         // مستلم نهائياً
        Terminated = 8,              // مفسوخ
        Cancelled = 9                // ملغى
    }
}

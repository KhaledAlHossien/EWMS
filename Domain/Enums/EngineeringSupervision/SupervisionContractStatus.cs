namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>
    /// حالة العقد. المرحلة 1 تضبط 1 و2 و3 و8 و9؛ والتنفيذ وما بعده (4–7) تضبطه وثائق المباشرة والانتهاء والاستلام
    /// في المرحلتين 2 و3. القيم لا يُعاد ترقيمها.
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

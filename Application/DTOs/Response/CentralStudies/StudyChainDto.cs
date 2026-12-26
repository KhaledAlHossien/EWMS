namespace Application.DTOs.Response.CentralStudies
{
    /// <summary>سلسلة الدراسة من الطلب إلى المشروع — للتنقل بين المستندات</summary>
    public class StudyChainDto
    {
        public int RequestId { get; set; }
        public string RequestNumber { get; set; } = string.Empty;
        public int RequestStatus { get; set; }
        /// <summary>فرع الدراسة ومساره: 1 السلسلة الكاملة، 2 تنسيق (السلسلة نفسها يملؤها التنسيق والارتباط عن الفرع الجغرافي)</summary>
        public int StudyBranchId { get; set; }
        public string StudyBranchName { get; set; } = string.Empty;
        public int Track { get; set; }
        public int? AssignmentId { get; set; }
        public string? AssignmentNumber { get; set; }
        public int? AssignmentStatus { get; set; }
        public int? ResponseId { get; set; }
        public int? ResponseStatus { get; set; }
        /// <summary>معاملة الديوان (خطوة ثابتة بعد الرد): فارغة ما لم تُنشأ</summary>
        public int? DiwanId { get; set; }
        public string? DiwanNumber { get; set; }
        public int? DiwanStatus { get; set; }
        /// <summary>مرحلة معاملة الديوان (StudyDiwanStage): 1 لدى الديوان … 5 رفض مركزي بانتظار مدير المشاريع … 8 جاهزة لصادر جديد</summary>
        public int? DiwanStage { get; set; }
        /// <summary>قرار الديوان المركزي كما حدده رئيس الفرع: 1 موافقة، 2 رفض (فارغ قبل الإحالة)</summary>
        public int? CentralDecision { get; set; }
        public int? StartOrderId { get; set; }
        public string? StartOrderNumber { get; set; }
        public int? StartOrderStatus { get; set; }
        public int? ProjectId { get; set; }
        public string? ProjectCode { get; set; }
        public int? ProjectStatus { get; set; }
        /// <summary>
        /// إصدار المشروع (1، ثم 2 فأكثر بعد إعادة فتح المسلَّم) — فارغ بلا مشروع. من الإصدار 2 يكتمل المشروع بتوقيع رئيس الفرع على
        /// ضبط الجودة: لا جدول زمني ولا طباعة وأرشفة ولا تسليم، فلا تُعرض خطوات منتظرة
        /// </summary>
        public int? ProjectVersion { get; set; }
        /// <summary>
        /// خطوة المشروع بعد عمل الأقسام (StudyQualityPhase: 1 عمل الأقسام، 2 عند ضبط الجودة، 3 اعتمده، 4 رُفع الجدول الزمني لتنفيذ المشروع،
        /// 5 طُبعت المخططات وأُرشفت) — فارغة بلا مشروع. لعقد «ضبط الجودة» و«الجدول الزمني لتنفيذ المشروع» و«الطباعة والأرشفة» و«تسليم المشروع»
        /// (5 مع ProjectStatus مكتمل = سُلِّم) بعد المشروع في خط الخطوات بكل صفحات السلسلة.
        /// </summary>
        public int? ProjectQualityPhase { get; set; }
        /// <summary>أعاده ضبط الجودة إلى الأقسام ولم يُحَل بعد (الخطوة 1 وآخر إعادة بعد آخر إحالة — لا رفض التسليم)</summary>
        public bool ProjectQualityReturned { get; set; }
        /// <summary>اكتملت تواقيع الجدول الزمني لتنفيذ المشروع (الخطوة 4 بلا اكتمالها = قيد التوقيع)</summary>
        public bool ProjectScheduleApproved { get; set; }
        /// <summary>اعتمده ضبط الجودة وينتظر توقيع رئيس الفرع (الخطوة 2 — 2026-12-12)</summary>
        public bool ProjectQualityAwaitingBranchHead { get; set; }
    }
}

using Application.Common;

namespace Application.Interfaces.Reports
{
    /// <summary>
    /// طلب تشغيل تقرير بعد التحقق من الفلاتر. Limit = أقصى الصفوف المرسلة؛ Strict = إن زاد العدد على الحد
    /// لا تُقرأ الصفوف (Excel/الطباعة تُرفض برسالة «ضيّق الفلاتر»)، وبدونه تُرسل أول Limit صفاً (المعاينة).
    /// </summary>
    public sealed record ReportRun(Viewer Viewer, ReportFilterValues Filters, int Limit, bool Strict);
}

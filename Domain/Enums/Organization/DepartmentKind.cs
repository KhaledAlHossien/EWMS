namespace Domain.Enums.Organization
{
    /// <summary>
    /// نوع القسم (طلب المستخدم 2026-12-15). فارغ (null) = عام، لا علاقة له بالدراسات.
    /// القيم تُحفظ رقماً: لا يُعاد ترقيمها ولا يُعاد استعمال رقم محذوف؛ النوع الجديد يأخذ الرقم التالي.
    /// لا تُقارن القيم مباشرة في الكود: الأسماء والفحوص في Application/Common/DepartmentKinds.
    /// </summary>
    public enum DepartmentKind
    {
        Central = 1,                  // مركزي
        CentralAdministrative = 2,    // مركزي إداري: إدارة المشاريع، إدارة التصميم
        CentralGeographic = 3,        // مركزي جغرافي: التنسيق والارتباط
        Geographic = 4,               // جغرافي
        GeographicAdministrative = 5  // جغرافي إداري
    }
}

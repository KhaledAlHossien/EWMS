namespace Domain.Enums.CentralStudiesBranch
{
    /// <summary>
    /// مرحلة المستند: تُنشأ مغلقة تلقائياً مع المشروع (بترتيب السلسلة: الطلب ← التكليف ← الرد ← الديوان ← أمر البدء)
    /// وتواريخها من المستند، ولا تدخل في نسبة الإنجاز. None = مرحلة عمل يضيفها القسم. لا تُعاد الأرقام (بيانات محفوظة).
    /// </summary>
    public enum StudyLinkedDocument { None = 0, Request = 1, Assignment = 2, Response = 3, StartOrder = 4, Diwan = 5 }
}

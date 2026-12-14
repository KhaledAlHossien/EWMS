namespace Domain.Enums.CentralStudiesBranch
{
    /// <summary>صفة الموقّع — لكل صفة صلاحية توقيع بحدّها الثابت (StudyRules.SignPermission)</summary>
    public enum StudySignerRole
    {
        FollowingDepartment = 1,      // القسم المتابع (قسم التكليف)
        PlanningAndProjects = 2,      // التخطيط وإدارة المشاريع
        CompetentDepartmentHead = 3,  // رئيس القسم المختص — قديمة: أُلغي توقيعه على أمر البدء 2026-11-29، تبقى لسطور موقّعة سابقاً (لا تُعاد القيمة لغيرها)
        BranchHead = 4,               // رئيس الفرع
        SendingDepartment = 5,        // القسم المرسل (قسم المخطط المعماري)
        DesignManagement = 6,         // إدارة التصميم
        QualityControl = 7,           // ضبط الجودة
        ProjectManagement = 8,        // إدارة المشاريع
        Coordination = 9              // التنسيق والارتباط (أول موقّع على تسليم مشاريع الأفرع الجغرافية)
    }
}

namespace Domain.Entities.CentralStudiesBranch
{
    // تعدادات فرع الدراسات المركزية — تُحفظ أرقاماً (INT). القيم ثابتة: لا يُعاد ترقيمها بعد النشر.

    /// <summary>حالة المستند الرسمي (الطلب، التكليف، الرد، أمر البدء)</summary>
    public enum StudyDocumentStatus
    {
        Draft = 1,            // مسودة: تُعدَّل وتُحذف
        PendingApproval = 2,  // أُرسل للاعتماد: ينتظر التواقيع بالترتيب
        Approved = 3,         // معتمد: يُبنى عليه المستند التالي
        Rejected = 4,         // رفضه أحد الموقّعين: يُعدَّل (يعود مسودة) ثم يُرسل من جديد
        Cancelled = 5         // ملغى: يبقى للأرشيف ولا يُحذف
    }

    public enum StudyUrgency { Urgent = 1, Normal = 2 }

    public enum StudyWorkType
    {
        Construction = 1,
        MaintenanceAndRestoration = 2,
        ConstructionAndMaintenanceAndRestoration = 3
    }

    public enum StudyPriority { TopSecretUrgent = 1, Urgent = 2, Normal = 3 }

    /// <summary>التوصية الفنية النهائية في إشعار الرد</summary>
    public enum StudyRecommendation { Accept = 1, Modify = 2, NotAvailable = 3 }

    /// <summary>نوع البناء في إشعار الرد. القيمتان 1 و2 محفوظتان في الردود السابقة فلا يتغير رقماهما؛ 3 أُضيفت 2026-11-28</summary>
    public enum StudyBuildingType { Rehabilitation = 1, NewConstruction = 2, PartialRehabilitation = 3 }

    public enum StudyProjectStatus { Running = 1, Suspended = 2, Completed = 3, Cancelled = 4 }

    public enum StudyStageStatus { NotStarted = 1, InProgress = 2, Closed = 3 }

    /// <summary>
    /// خطوات المشروع بعد عمل الأقسام — إلزامية في المسارين (العمود QualityPhase):
    /// Execution تعمل الأقسام (مراحل العمل لمن يدير خطة المشروع) ← إحالة ← QualityControl: قسم ضبط الجودة وحده يضيف مراحله ومهامها
    /// ← اعتماد بتوقيع رئيسه ← QualityApproved: التخطيط وإدارة المشاريع يرفع مخطط التنفيذ الزمني (PDF + XML) ويؤكده
    /// ← ScheduleUploaded: مكتب الطباعة والأرشفة يطبع المخططات ويؤكد (2026-12-05) ← Archived: يُرسل تسليم المشروع للتوقيع تلقائياً،
    /// وبآخر توقيع يكتمل المشروع. إعادة الجودة (بسبب) ورفض التسليم يعيدان المشروع إلى Execution.
    /// </summary>
    public enum StudyQualityPhase { Execution = 1, QualityControl = 2, QualityApproved = 3, ScheduleUploaded = 4, Archived = 5 }

    /// <summary>ملفا مخطط التنفيذ الزمني للمشروع: نسخة PDF للقراءة والطباعة، وملف XML من MS Project يُعرض تفاعلياً</summary>
    public enum StudyScheduleFileKind { Pdf = 1, Xml = 2 }

    public enum StudyTaskStatus { NotStarted = 1, InProgress = 2, Done = 3 }

    /// <summary>مهمة المرحلة تُسند إلى قسم مشارك أو مكتب منه أو عضو في الفريق (نفس آلية لوحة المهام، بلا ارتباط بها)</summary>
    public enum StudyTaskTarget { Department = 1, Office = 2, User = 3 }

    /// <summary>عمود التمييز في جدول المخططات (TPH): كل نوع صنف مستقل في الكود</summary>
    public enum DrawingKind { Architectural = 1, Structural = 2, Mep = 3, Interior = 4, Technical = 5 }

    public enum DrawingStatus { InPreparation = 1, PendingReview = 2, Approved = 3, Rejected = 4 }

    /// <summary>قرار موقّع، وقرار اعتماد المخططات الأولي (CDA)</summary>
    public enum StudyDecision { Pending = 1, Approved = 2, ApprovedWithNotes = 3, Rejected = 4 }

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

    /// <summary>
    /// مسار فرع الدراسة: كلاهما بالسلسلة نفسها (التكليف ← الرد ← الديوان ← أمر البدء ← المشروع)، لكن مستندات الفرع
    /// الجغرافي بعد التكليف ومشروعه (مراحله ومهامه) يتولاها التنسيق والارتباط نيابةً عن الفرع (2026-11-29، 2026-12-01).
    /// </summary>
    public enum StudyTrack { Full = 1, Coordination = 2 }

    /// <summary>
    /// مرحلة المستند: تُنشأ مغلقة تلقائياً مع المشروع (بترتيب السلسلة: الطلب ← التكليف ← الرد ← الديوان ← أمر البدء)
    /// وتواريخها من المستند، ولا تدخل في نسبة الإنجاز. None = مرحلة عمل يضيفها القسم. لا تُعاد الأرقام (بيانات محفوظة).
    /// </summary>
    public enum StudyLinkedDocument { None = 0, Request = 1, Assignment = 2, Response = 3, StartOrder = 4, Diwan = 5 }

    /// <summary>عدّاد الترقيم: رقم متسلسل لكل نوع وسنة</summary>
    public enum StudyDocumentType { Request = 1, Assignment = 2, StartOrder = 3, DesignApproval = 4, Response = 5, Diwan = 6 }

    /// <summary>نوع السجل المتأثر في سجل الدراسة، ومالك المرفق</summary>
    public enum StudyEntityType
    {
        Request = 1,
        Assignment = 2,
        Response = 3,
        StartOrder = 4,
        Project = 5,
        Stage = 6,
        Task = 7,
        Drawing = 8,
        Version = 9,
        DesignApproval = 10,
        Attachment = 11,
        ProjectDepartment = 12,
        ProjectMember = 13,
        DiwanTransaction = 14,
        ExecutionSchedule = 15,  // مخطط التنفيذ الزمني للمشروع (المعرّف = رقم المشروع) — يُعتمد بالتواقيع (2026-12-10)
        QualityApproval = 16     // اعتماد خطوة ضبط الجودة (المعرّف = رقم المشروع): ضبط الجودة ثم رئيس الفرع (2026-12-12)
    }

    public enum StudyLogAction
    {
        Created = 1,
        Edited = 2,
        Submitted = 3,   // أُرسل للاعتماد
        Approved = 4,    // توقيع بالموافقة أو اعتماد نهائي
        Rejected = 5,
        Cancelled = 6,
        Closed = 7,      // إغلاق مرحلة
        Deleted = 8,
        Reopened = 9,    // إعادة فتح مرحلة
        Reactivated = 10,
        Downloaded = 11  // تنزيل مضغوط لمخططات المشروع (2026-12-10)
    }
}

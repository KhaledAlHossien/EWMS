namespace Domain.Enums.Notifications
{
    public enum NotificationType
    {
        VacationSubmitted = 1,               // طلب إجازة جديد بانتظار رئيس القسم
        VacationApprovedByManager = 2,        // وافق رئيس القسم (ما زالت بانتظار رئيس الفرع)
        VacationForwardedToBranchManager = 3, // وصل الطلب لرئيس الفرع بعد موافقة رئيس القسم
        VacationRejectedByManager = 4,        // رفض رئيس القسم
        VacationApprovedFinal = 5,            // اعتماد نهائي من رئيس الفرع
        VacationRejectedByBranchManager = 6,  // رفض نهائي من رئيس الفرع
        VacationCancelled = 7,                // ألغى الموظف طلبه بنفسه
        // 8 محجوزة: كانت WorkTaskAssigned (أُزيلت ميزة مهام العمل 2026-11-24) — لا تُعِد استعمالها
        TaskAssigned = 9,                     // مهمة جديدة على لوحة المهام (للجهة المُسندة إليها)
        TaskStatusChanged = 10,               // تغيّرت حالة مهمة أسندتُها
        TaskCommented = 11,                   // تعليق جديد على مهمة
        MaintenanceRequestCreated = 12,       // طلب صيانة جديد (لرئيس القسم)
        MaintenanceAssigned = 13,             // نُقل طلب/مهمة صيانة إلى موظف آخر
        MaintenanceStatusChanged = 14,        // تغيّرت حالة طلب صيانة أو عُدّل
        MaintenanceTransferRequested = 15,    // طلب فني تحويل طلب صيانة (لرئيس القسم)
        MaintenanceTransferDecided = 16,      // قرار رئيس القسم على طلب التحويل (للفني)
        SparePartLowStock = 17,               // نزلت قطعة غيار تحت حدها الأدنى (لمن يُدخل المخزون في القسم)
        DeviceRepairCostThreshold = 18,       // (متوقف 2026-10-08: حُذف حد التكلفة من أنواع الأجهزة) يبقى للإشعارات القديمة فقط
        TaskDueSoon = 19,                     // مهمة يحين موعدها اليوم أو غداً
        TaskOverdue = 20,                     // تجاوزت مهمة موعد تسليمها
        TaskAttachmentAdded = 21,             // أُرفق ملف بمهمة
        TaskRecurrenceStopped = 22,           // توقفت مهمة دورية لتعذّر إنشائها (لصاحبها)
        ToDoItemDueSoon = 23,                 // بند في مفكرتي يستحق اليوم أو غداً
        ToDoItemOverdue = 24,                 // بند في مفكرتي تجاوز موعده
        LoginLocked = 25,                     // أُوقف الدخول إلى حسابك مؤقتاً بعد محاولات خاطئة متكررة (لصاحب الحساب)
        StudyApprovalRequested = 26,          // مستند دراسات بانتظار توقيع صفتك (تكليف، رد، أمر بدء، CDA، تسليم مشروع)
        StudyDocumentDecided = 27,            // اعتُمد مستند دراسات أنشأته نهائياً أو رُفض (لمنشئه)
        StudyTaskAssigned = 28,               // مهمة جديدة في مرحلة مشروع دراسات (للمسند إليه أو مكتبه/قسمه)
        StudyNextStepReady = 29,              // اعتُمد مستند دراسات وبانتظار من يصدر المستند التالي (لأصحاب صلاحية إصداره)
        StudyProjectReactivated = 30,        // أُعيد تفعيل مشروع دراسات ملغى
        StudyProjectDepartmentAdded = 31,    // أُضيف قسمك مشاركاً في مشروع دراسات (لرئيس القسم)
        StudyStageAssigned = 32,             // أُسندت إلى قسمك مرحلة في مشروع دراسات (لمن يوزّع مهامها في القسم)
        StudyProjectProgress = 33,           // محطة في مشروع دراسات يتابعه (لحاملي FollowStudyProjects في فرعه — إدارة المشاريع)
        SupervisionStudyReady = 34,          // دراسة سُلّمت وجاهزة للتنفيذ (لمن يفتح مشاريع الإشراف)، أو تغيّر إصدار دراسة لها مشروع إشراف (لمتابعه)
        SupervisionProjectAssigned = 35,     // عُيّنت متابعاً لمشروع إشراف
        SupervisionGuaranteeExpiring = 36,   // كفالة محجوزة تنتهي قريباً أو انتهت (لمتابع المشروع، وإلا لمن يعدّل الكفالات في الفرع)
        SupervisionProjectStale = 37,        // مشروع إشراف جارٍ بلا تحديث منذ مدة الإعدادات (لمتابعه، وإلا لمن يعدّل المشاريع في الفرع)
        SupervisionVisitAssigned = 38,       // سُجّلت زيارة ميدانية باسمك أو تغيّر موعدها أو أُلغيت (لمن يخرج إليها)
        SupervisionVisitResultsDue = 39,     // زيارة مضت مهلة إدخال نتائجها (لمن خرج إليها، وإلا لمتابع المشروع)
        SupervisionNextVisitDue = 40,        // حلّ موعد الزيارة التالية ولا زيارة مسجّلة (لمتابع المشروع)
        SupervisionFindingsOverdue = 41,     // ملاحظات ميدانية تجاوزت موعد معالجتها (لمتابع المشروع)
        SupervisionContractTime = 42,        // مضى ربع مدة العقد أو نصفها أو ثلاثة أرباعها، أو اقتربت نهايتها أو انتهت (لمتابع المشروع)
        SupervisionQuantitiesConsumed = 43,  // بلغ المنفَّذ 80% من كميات العقد (لمتابع المشروع)
        SupervisionContractMilestone = 44,   // بدأت أعمال عقد أو انتهت، أو استُلم مؤقتاً أو نهائياً (لمتابع المشروع)
        SupervisionApprovalRequested = 45,   // وثيقة إشراف بانتظار توقيعك: بمنصبك أو بعضوية لجنتها (لموقّعي الخطوة التي جاء دورها)
        SupervisionDocumentDecided = 46,     // اعتُمدت وثيقة إشراف أعددتها أو رُفضت، أو اكتملت تواقيعها وتنقصها صورتها (لمن أعدّها)
        SupervisionNextStep = 47,            // حلّت خطوة تالية في استلام عقد أو غرامته أو تقييمه (لمن يملك صلاحية إعدادها)
        SupervisionWarrantyEnding = 48,      // ضمان عقد مستلم مؤقتاً ينتهي قريباً (لمتابع المشروع)
        SupervisionTenderStep = 49,          // وصلت عملية تعاقد إلى خطوتك: اعتماد، إعلان، فض، تسعير، تظلم، ترسية، عقد (لمن يملك صلاحية الخطوة)
        SupervisionTenderAlert = 50,         // عملية تعاقد تأخرت: لا لجنة سارية قبل انتهاء الاستلام، أو انتهى ولم يبدأ الفض، أو اقتربت مهلة الفائز أو مضت
        SupervisionContractStep = 51,        // اقترب موعد توقيع عقد أو تصديقه أو أمر مباشرته، أو لم يظهر بدء المقاول بالعمل (لصاحب الخطوة ولمتابع المشروع)
        SupervisionContractorWarning = 52    // بلغت غرامة تأخير عقد سقفها فيُنظر في إنذار مقاوله (لمن يُعدّ الإنذارات)، أو انتهت مهلة إنذار (لمتابع المشروع)
    }
}

namespace Application.Features.CentralStudies
{
    /// <summary>أسماء صلاحيات فرع الدراسات التي تفحصها الـ handlers (تعريفها ووصفها في AppPermissions.All)</summary>
    public static class StudyPermissions
    {
        public const string ViewLookups = "ViewStudyLookups";
        public const string ViewRequests = "ViewStudyRequests";
        public const string EditRequest = "EditStudyRequest";
        public const string ViewAssignments = "ViewStudyAssignments";
        public const string EditAssignment = "EditStudyAssignment";
        public const string ViewResponses = "ViewStudyResponses";
        public const string EditResponse = "EditStudyResponse";
        public const string ViewDiwan = "ViewStudyDiwanTransactions";
        public const string CreateDiwan = "CreateStudyDiwanTransaction";
        public const string EditDiwan = "EditStudyDiwanTransaction";
        public const string DeleteDiwan = "DeleteStudyDiwanTransaction";
        public const string ViewStartOrders = "ViewStudyStartOrders";
        public const string EditStartOrder = "EditStudyStartOrder";
        public const string CancelDocuments = "CancelStudyDocuments";
        public const string ViewProjects = "ViewStudyProjects";
        public const string EditProject = "EditStudyProject";
        public const string AddProjectMember = "AddStudyProjectMember";
        public const string UpdateTaskProgress = "UpdateStudyTaskProgress";
        public const string ViewDrawings = "ViewStudyDrawings";
        public const string EditDrawing = "EditStudyDrawing";
        public const string EditVersion = "EditArchitecturalVersion";
        public const string ViewActivityLog = "ViewStudyActivityLog";
        public const string EditResponsePlanning = "EditStudyResponsePlanning";
        /// <summary>مدة إعداد الدراسة بتقدير مكتب التخطيط في إشعار الرد (حقل منفصل عن مدة جزء التخطيط)</summary>
        public const string SetPlanningOfficeDays = "SetStudyPlanningOfficeDuration";
        public const string PrintDocuments = "PrintStudyDocuments";
        public const string ViewFullProject = "ViewFullStudyProject";
        public const string ViewDepartmentTasks = "ViewDepartmentStudyTasks";
        public const string ViewOfficeTasks = "ViewOfficeStudyTasks";
        public const string HandleDiwanRejection = "HandleStudyDiwanRejection";
        public const string SignAsBranchHead = "SignStudyAsBranchHead";
        /// <summary>ضبط الجودة: توقيع CDA، واعتماد خطوة الجودة في المشروع أو إعادته إلى الأقسام</summary>
        public const string SignAsQualityControl = "SignStudyAsQualityControl";
        /// <summary>إدارة التصميم: توقيعها في اعتماد المخططات الأولي، وموافقتها على الجدول الزمني لتنفيذ المشروع (2026-12-10)</summary>
        public const string SignAsDesignManagement = "SignStudyAsDesignManagement";
        public const string SignAsPlanning = "SignStudyAsPlanning";
        /// <summary>الجدول الزمني لتنفيذ المشروع: رفع ملفيه (PDF وXML) وتأكيد الخطوة بعد اعتماد ضبط الجودة — للتخطيط وإدارة المشاريع</summary>
        public const string UploadSchedule = "UploadStudyExecutionSchedule";
        /// <summary>الطباعة والأرشفة: عرض مخططات المشروع وملفاتها وطباعتها وتأكيد الخطوة بعد الجدول الزمني لتنفيذ المشروع — لمكتب الطباعة والأرشفة</summary>
        public const string ArchiveDrawings = "ArchiveStudyProjectDrawings";
        /// <summary>تأكيد تسليم المشروع بعد الطباعة والأرشفة — للديوان والتنسيق والارتباط (2026-12-10)</summary>
        public const string ConfirmHandover = "ConfirmStudyProjectHandover";
        /// <summary>متابعة مشاريع الفرع حتى التسليم: إشعار عند كل محطة — لإدارة المشاريع (2026-12-15)</summary>
        public const string FollowProjects = "FollowStudyProjects";
        /// <summary>إعادة فتح مشروع مسلَّم كإصدار جديد (V2…) إلى مراحل العمل ثم ضبط الجودة (2026-12-20)</summary>
        public const string ReopenProject = "ReopenStudyProject";
    }
}

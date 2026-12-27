namespace Application.Common
{
    /// <summary>
    /// المصدر الوحيد لكل صلاحيات النظام (قرار المستخدم 2026-09-30: صلاحية منفصلة لكل عملية).
    /// - DbSeeder يضيفها لقاعدة البيانات ويمنحها كلها للسوبر ادمن.
    /// - AddAPIRigstrationServices يسجّل سياسة (Policy) بنفس الاسم لكل واحدة.
    /// لإضافة صلاحية: أضفها هنا فقط ثم استخدم اسمها في [Authorize(Policy = "...")].
    /// لإعادة تسمية/حذف صلاحية: تحتاج migration (الـ seeder يضيف فقط) — راجع Split_All_Permissions.
    ///
    /// كل قراءة لها صلاحية "عرض" أيضاً (قرار المستخدم 2026-09-30)، حتى القوائم التي تملأ النماذج:
    /// من يقدّم إجازة يحتاج ViewVacationTypes، ومن يسجّل طلب صيانة يحتاج ViewMaintenanceLookups،
    /// ومن يختار قسماً/فرعاً في أي نموذج يحتاج ViewDepartments — امنحها مع صلاحية الإنشاء/التعديل المقابلة.
    /// وطلب الصيانة يُربط بجهاز موجود: من يقدّم أو يعدّل طلباً يحتاج ViewMaintenanceDevices (وإضافة جهاز جديد CreateMaintenanceDevice).
    /// </summary>
    public static class AppPermissions
    {
        public sealed record Definition(string Name, string Description);

        public static readonly IReadOnlyList<Definition> All =
        [
            new("ViewUsers",   "عرض المستخدمين"),
            new("CreateUser",  "إضافة مستخدم"),
            new("EditUser",    "تعديل مستخدم"),
            new("ToggleUserActive", "تفعيل حسابات الموظفين وتعطيلها (دون تعديل بياناتهم)"),
            new("DeleteUser",  "حذف مستخدم"),

            new("ViewBranches", "عرض الفروع"),
            new("CreateBranch", "إضافة فرع"),
            new("EditBranch",   "تعديل فرع"),
            new("DeleteBranch", "حذف فرع"),

            new("ViewDepartments",  "عرض الأقسام"),
            new("CreateDepartment", "إضافة قسم"),
            new("EditDepartment",   "تعديل قسم"),
            new("DeleteDepartment", "حذف قسم"),

            new("ViewOffices",  "عرض المكاتب"),
            new("CreateOffice", "إضافة مكتب"),
            new("EditOffice",   "تعديل مكتب"),
            new("DeleteOffice", "حذف مكتب"),

            new("ViewRoles",  "عرض الأدوار والصلاحيات"),
            new("CreateRole", "إضافة دور"),
            new("EditRole",   "تعديل دور وصلاحياته"),
            new("DeleteRole", "حذف دور"),

            // إعدادات النظام: الرسائل الترحيبية (للمؤسسة كلها) — رسالة عشوائية من المفعّلة تظهر لكل مستخدم عند تسجيل الدخول
            new("ViewWelcomeMessages",  "عرض الرسائل الترحيبية التي تظهر عند تسجيل الدخول (للمؤسسة كلها)"),
            new("CreateWelcomeMessage", "إضافة رسالة ترحيبية (للمؤسسة كلها)"),
            new("EditWelcomeMessage",   "تعديل رسالة ترحيبية أو تفعيلها وتعطيلها (للمؤسسة كلها)"),
            new("DeleteWelcomeMessage", "حذف رسالة ترحيبية (للمؤسسة كلها)"),
            // إعدادات الدوام ومواقيت الصلاة (2026-12-05): القراءة نفسها (WorkdaySettings/Get) متاحة لكل مستخدم مسجّل لأن الواجهة تحتاجها لكل موظف؛
            // صلاحية العرض تفتح صفحة الإعدادات في الإدارة فقط
            new("ViewWorkdaySettings",  "عرض إعدادات الدوام ومواقيت الصلاة"),
            new("EditWorkdaySettings",  "تعديل إعدادات الدوام ومواقيت الصلاة (للمؤسسة كلها)"),

            // كل صلاحية تحمل حدّها الثابت في معناها، ويطبّقه الـ handler (قرار المستخدم 2026-10-03: Role-Permission فقط، بلا نطاقات)
            new("ViewVacations",           "عرض إجازاتي"),
            new("ViewDepartmentVacations", "عرض إجازات موظفي قسمه وإحصائياتها"),
            new("ViewBranchVacations",     "عرض إجازات موظفي فرعه وإحصائياتها"),
            new("CreateVacation",          "تقديم طلب إجازة"),
            new("CancelVacation",          "إلغاء طلب إجازة"),
            new("ApproveVacationFirst",    "الموافقة الأولى على إجازات موظفي فرعه أو رفضها"),
            new("ApproveVacationFinal",    "الاعتماد النهائي لإجازات موظفي فرعه أو رفضها"),
            new("PrintVacation",           "طباعة نموذج طلب الإجازة (للإجازات التي يستطيع عرضها)"),

            new("ViewVacationTypes",  "عرض أنواع الإجازات"),
            new("CreateVacationType", "إضافة نوع إجازة"),
            new("EditVacationType",   "تعديل نوع إجازة"),
            new("DeleteVacationType", "حذف نوع إجازة"),

            // العطل الرسمية: لا تُحسب من مدة الإجازة (مع الجمعة)
            new("ViewHolidays",  "عرض العطل الرسمية"),
            new("CreateHoliday", "إضافة عطلة رسمية"),
            new("EditHoliday",   "تعديل عطلة رسمية"),
            new("DeleteHoliday", "حذف عطلة رسمية"),

            // لوحات المتابعة: لوحة وحدة المستخدم وما تحتها (لا لوحة بلا صلاحية، حتى الشخصية)
            new("ViewOrganizationDashboard", "لوحة نظرة عامة على المؤسسة كلها (كل الفروع)"),
            new("ViewMyDashboard",           "لوحتي الشخصية في لوحة المتابعة"),
            new("ViewBranchDashboard",     "لوحة متابعة فرعه وأقسامه ومكاتبه"),
            new("ViewDepartmentDashboard", "لوحة متابعة قسمه ومكاتبه"),
            new("ViewOfficeDashboard",     "لوحة متابعة مكتبه"),
            new("ViewBranchMap",           "عرض خريطة سوريا ببيانات فرعه في لوحة المتابعة"),

            // لوحة المهام المُسندة: ViewTaskBoard تفتح اللوحة (واستقبال ما أُسند للمستخدم شخصياً)، والإسناد والتولّي بصلاحياتهما
            new("ViewTaskBoard",          "الوصول إلى لوحة المهام واستقبال المهام المسندة إليه شخصياً"),
            new("AssignTaskToDepartment", "إسناد مهام لأقسام فرعه"),
            new("AssignTaskToOffice",     "إسناد مهام لمكاتب قسمه"),
            new("AssignTaskToUser",       "إسناد مهام لموظفي مكتبه"),
            new("HandleUnitTasks",        "تولّي المهام المسندة لوحدته (تغيير حالتها وتفويضها)"),
            new("ViewTaskStats",          "عرض إحصائيات المهام ضمن نطاقه (الإنجاز في الموعد والمتأخرات لكل جهة)"),

            new("ViewNotifications", "عرض الإشعارات واستلامها (الجرس والتنبيهات اللحظية)"),

            // المواقع (2026-10-11): سجل مشترك فريد بين كل الفروع، تُبنى عليه خرائط الفروع — الحد: كل المواقع
            new("ViewSites",  "عرض سجل المواقع المشترك (كل المواقع)"),
            new("CreateSite", "إضافة موقع إلى السجل المشترك"),
            new("EditSite",   "تعديل بيانات أي موقع (الاسم والإحداثيات تظهر لكل الفروع)"),
            new("DeleteSite", "حذف موقع (إن لم يكن عليه تركيبات أو بيانات لأي فرع)"),

            // طبقات خرائط الفروع (1.2.0): الطبقة وحقولها ملك الفرع — الحد: طبقات فرعي
            new("ViewMapLayers",  "عرض طبقات خريطة فرعي وحقولها"),
            new("CreateMapLayer", "إنشاء طبقة في خريطة فرعي وتعريف حقولها"),
            new("EditMapLayer",   "تعديل طبقات فرعي وحقولها (إضافة حقل، إخفاؤه أو حذفه)"),
            new("DeleteMapLayer", "حذف طبقة من خريطة فرعي (إن لم تكن عليها سجلات)"),
            // سجلات الطبقات: كل سجل يحمل قسم من أدخله — الحد: سجلات قسمي، أو فرعي كله مع ViewBranchMapEntries
            new("ViewDepartmentMapEntries", "عرض سجلات طبقات فرعي التي أدخلها قسمي"),
            new("ViewBranchMapEntries",     "عرض سجلات طبقات فرعي كلها (كل الأقسام) وإدارتها ضمن صلاحياتي"),
            new("CreateMapEntry", "إضافة سجل طبقة على موقع (يُسجَّل باسم قسمي)"),
            new("EditMapEntry",   "تعديل سجلات الطبقات التي أراها"),
            new("DeleteMapEntry", "حذف سجلات الطبقات التي أراها"),

            // توثيق الأجهزة (كتالوج أجهزة مشترك / تركيبات) — العرض متاح أيضاً لمن يملك الإضافة أو التعديل أو الحذف (AnyOf).
            // التركيب يُسجَّل باسم قسم من أضافه وفرعه (2026-10-11): الحد = تركيبات قسمي، أو فرعي مع ViewBranchDevices
            new("ViewDevices",  "عرض كتالوج الأجهزة وتركيبات قسمي وسجلها (بلا كلمات السر)"),
            new("ViewBranchDevices", "عرض تركيبات الأجهزة في فرعي كله وإدارتها ضمن صلاحياتي (لا قسمي فقط)"),
            new("CreateDevice", "إضافة أجهزة للكتالوج وتركيبات (تُسجَّل باسم قسمي) واستيرادها من Excel"),
            new("EditDevice",   "تعديل الأجهزة والتركيبات التي أراها"),
            new("DeleteDevice", "حذف الأجهزة والتركيبات التي أراها"),
            new("RevealDevicePasswords", "إظهار كلمات سر التركيبات التي أراها ونسخها (يُسجَّل كل إظهار)"),

            new("ViewMaintenanceTasks",  "عرض مهام الصيانة"),
            new("CreateMaintenanceTask", "إضافة مهمة صيانة"),
            new("EditMaintenanceTask",   "تعديل مهمة صيانة"),
            new("DeleteMaintenanceTask", "حذف مهمة صيانة"),
            new("AssignMaintenanceTask", "توجيه مهمة صيانة أو نقلها إلى موظف من قسمه"),

            new("ViewDepartmentMaintenance", "الاطلاع على سجلات صيانة قسمه (وتعديلها وحذفها لمن يملك صلاحيتهما)"),

            new("ViewMaintenanceRequests",  "عرض طلبات الصيانة والبحث فيها"),
            new("CreateMaintenanceRequest", "تقديم طلب صيانة"),
            new("EditMaintenanceRequest",   "تعديل بيانات طلب صيانة (وحالته عند التعديل تحتاج صلاحية تغيير الحالة)"),
            new("ChangeMaintenanceStatus",  "تغيير حالة طلب صيانة (دون تعديل بياناته)"),
            new("DeleteMaintenanceRequest", "حذف طلب صيانة"),
            new("ViewMaintenanceStats",     "عرض إحصائيات الصيانة (طلبات ومهام: سجلاته وسجلات قسمه لمن يملك الاطلاع على القسم)"),
            new("AssignMaintenanceRequest", "نقل طلب صيانة من قسمه إلى موظف آخر من قسمه"),
            new("ViewMyMaintenanceRequests", "متابعة طلبات صيانة أجهزته (هو عميلها) وحالتها"),
            new("RequestMaintenanceTransfer", "طلب تحويل طلب صيانة مسند إليه إلى موظف آخر (يقرّره رئيس القسم)"),
            new("SignMaintenanceReceipt",   "توقيع أوراق تسليم طلبات صيانة قسمه (اسمه وتوقيعه في الطباعة)"),

            // أجهزة الصيانة: سجل مشترك لمن يملك الصلاحية (تُمنح لموظفي قسم الصيانة) — بلا حدّ قسم
            new("ViewMaintenanceDevices",  "عرض أجهزة الصيانة والبحث فيها بالرقم التسلسلي"),
            new("CreateMaintenanceDevice", "إضافة جهاز صيانة"),
            new("EditMaintenanceDevice",   "تعديل بيانات جهاز صيانة"),
            new("DeleteMaintenanceDevice", "حذف جهاز صيانة (إن لم تكن له طلبات)"),

            // قوائم المهام الشخصية (ToDoList): كل صلاحية على قوائمه هو فقط (والسوبر ادمن كلها)
            new("ViewToDoLists",  "عرض قوائم مهامه الشخصية"),
            new("CreateToDoList", "إضافة قائمة مهام شخصية"),
            new("EditToDoList",   "تعديل قوائم مهامه الشخصية"),
            new("DeleteToDoList", "حذف قوائم مهامه الشخصية"),

            // التوقيع الإلكتروني: رفع توقيعي وتغييره بكلمة المرور، ويُحفظ مع قراراتي الموقَّعة (الاعتماد النهائي للإجازة والرفض)
            new("ManageMySignature", "رفع توقيعه الإلكتروني وتغييره (يُطلب تأكيد كلمة المرور)"),

            // أجهزة الصيانة: سجل مشترك لمن يملك الصلاحية (تُمنح لموظفي قسم الصيانة) — بلا حدّ قسم
            new("ViewMaintenanceDevices",  "عرض أجهزة الصيانة والبحث فيها بالرقم التسلسلي"),
            new("CreateMaintenanceDevice", "إضافة جهاز صيانة"),
            new("EditMaintenanceDevice",   "تعديل بيانات جهاز صيانة"),
            new("DeleteMaintenanceDevice", "حذف جهاز صيانة (إن لم تكن له طلبات)"),

            // مخزون قطع الغيار: مخزون لكل قسم — كل صلاحية حدّها قطع قسمه (مدير النظام: كل الأقسام)
            new("ViewSpareParts",        "عرض قطع غيار مخزون قسمه وحركاتها"),
            new("CreateSparePart",       "إضافة قطعة غيار إلى مخزون قسمه"),
            new("EditSparePart",         "تعديل بيانات قطعة غيار في مخزون قسمه"),
            new("DeleteSparePart",       "حذف قطعة غيار من مخزون قسمه (إن لم تكن لها حركات)"),
            new("ReceiveSpareParts",     "إدخال قطع غيار إلى مخزون قسمه (ويصله تنبيه نزول القطعة تحت حدها الأدنى)"),
            new("AdjustSparePartStock",  "تسوية رصيد قطعة غيار في مخزون قسمه (جرد أو تالف)"),
            new("IssueSparePart",        "صرف قطع غيار على طلبات الصيانة وإعادتها (طلباته، وطلبات قسمه لمن يملك الاطلاع على القسم)"),
            new("ViewSparePartReports",  "تقارير قطع غيار قسمه: أكثر القطع صرفاً وتكلفة الأجهزة"),

            new("ViewMaintenanceLookups", "عرض أنواع الأجهزة والشركات والأعطال وحالات الطلب"),
            new("CreateMaintenanceLookup", "إضافة أنواع الأجهزة والشركات والأعطال وحالات الطلب"),
            new("EditMaintenanceLookup",   "تعديل أنواع الأجهزة والشركات والأعطال وحالات الطلب"),
            new("DeleteMaintenanceLookup", "حذف أنواع الأجهزة والشركات والأعطال وحالات الطلب"),

            // مركز التقارير (2026-10-12): صلاحية سحب لكل تقرير (معاينة + Excel + طباعة)، حدّها حدّ صفحة بياناته، وكل سحب يُسجَّل
            new("ExportVacationsReport",      "سحب تقرير سجل الإجازات (إجازاته، وإجازات قسمه أو فرعه حسب صلاحيات عرض الإجازات)"),
            new("ExportVacationUsageReport",  "سحب تقرير استهلاك الإجازات الشهري (بحدود عرض الإجازات نفسها، من الإجازات المعتمدة)"),
            new("ExportUsersReport",          "سحب تقرير الموظفين بهواتفهم وأرقامهم الذاتية (موظفو فرعه، والمؤسسة كلها لنظرة المؤسسة)"),
            new("ExportStructureReport",      "سحب تقرير الهيكل التنظيمي وأعداد الموظفين (فرعه، والمؤسسة كلها لنظرة المؤسسة)"),
            new("ExportMaintenanceRequestsReport", "سحب تقرير طلبات الصيانة (طلباته، وطلبات قسمه لمن يملك الاطلاع على القسم)"),
            new("ExportTechniciansReport",    "سحب تقرير أداء الفنيين (بحدود طلبات الصيانة نفسها)"),
            new("ExportSparePartMovementsReport", "سحب تقرير حركات قطع الغيار (مخزون قسمه)"),
            new("ExportSparePartStockReport", "سحب تقرير مخزون قطع الغيار وقيمته (مخزون قسمه)"),
            new("ExportInstallationsReport",  "سحب تقرير التركيبات وتصديرها من صفحتها (التركيبات التي يراها، بلا كلمات السر)"),
            new("ExportSitesReport",          "سحب تقرير المواقع (السجل المشترك كله)"),
            new("ExportMapEntriesReport",     "سحب تقرير سجلات طبقة خريطة (السجلات التي يراها من طبقات فرعه)"),
            new("ExportTasksReport",          "تصدير مهام لوحة المهام إلى Excel (المهام التي يراها في اللوحة)"),
            // تقارير فرع الدراسات (2026-12-06): حدّها حدّ صفحات الدراسات (دراسات فرعه، والمؤسسة لنظرة المؤسسة)
            new("ExportStudyRequestsReport",    "سحب تقرير سجل طلبات الدراسة وخطوة كل دراسة في السلسلة (دراسات فرعه)"),
            new("ExportStalledStudiesReport",   "سحب تقرير الدراسات المتوقفة بلا نشاط ومن يُنتظر منه الإجراء (دراسات فرعه)"),
            new("ExportStudyProjectsReport",    "سحب تقرير حالة مشاريع الدراسات وإنجازها وتأخرها (مشاريع فرعه لمن يرى المشروع كاملاً، وإلا المشاريع التي يديرها)"),
            new("ExportStudyLateStagesReport",  "سحب تقرير مراحل المشاريع المتأخرة (مشاريع فرعه لمن يرى المشروع كاملاً، والمشاريع التي يديرها، ومراحل قسمه لمن يرى مهام قسمه)"),
            new("ExportStudySignaturesReport",  "سحب تقرير مدة التواقيع على مستندات الدراسات والمعلّق منها (دراسات فرعه)"),
            new("ExportStudyCostsReport",       "سحب تقرير التكلفة التقديرية والمساحات من إشعارات الرد (دراسات فرعه)"),
            new("ExportStudyAssignmentDeadlinesReport", "سحب تقرير التكليفات ومواعيد الرد عليها والتأخر عنها (دراسات فرعه)"),
            new("ExportStudyBuildingsReport",   "سحب تقرير مباني الدراسات ومساحاتها وسعر المتر وكلفته من إشعارات الرد (دراسات فرعه)"),
            new("ExportStudyResourcesReport",   "سحب تقرير الكوادر الهندسية والموارد اللوجستية المقدّرة في إشعارات الرد (دراسات فرعه)"),
            new("ExportStudyRecommendationsReport", "سحب تقرير توصيات إشعارات الرد حسب القسم أو الجهة أو المحافظة (دراسات فرعه)"),
            new("ExportStudyDiwanReport",       "سحب تقرير معاملات الديوان وجولاتها ومدة الرد المركزي (دراسات فرعه)"),
            new("ExportStudyQualityReport",     "سحب تقرير جولات ضبط الجودة (مشاريع فرعه لمن يرى المشروع كاملاً، وإلا المشاريع التي يديرها)"),
            new("ExportStudyDeliveredReport",   "سحب تقرير المشاريع المسلّمة ومدة كل خطوة (مشاريع فرعه لمن يرى المشروع كاملاً، وإلا المشاريع التي يديرها)"),
            new("ExportStudyTaskLoadReport",    "سحب تقرير حِمل مهام المشاريع لكل قسم أو مكتب أو موظف (مشاريع فرعه لمن يرى المشروع كاملاً، والمشاريع التي يديرها، ومهام قسمه لمن يرى مهام قسمه)"),
            new("ExportStudyDrawingsReport",    "سحب تقرير سجل مخططات المشاريع ونسخها واعتماداتها (دراسات فرعه)"),
            new("ViewReportLog",              "عرض سجل سحب التقارير (سحوبات موظفي فرعه، والمؤسسة كلها لنظرة المؤسسة)"),

            // ════════ فرع الدراسات المركزية (حدّ كل صلاحية = دراسات فرعه، والمؤسسة كلها لنظرة المؤسسة، ما لم يُذكر غيره) ════════
            new("ViewStudyLookups",  "عرض قوائم الدراسات: أنواع المرفقات والاختصاصات الهندسية وأفرع الدراسات"),
            new("CreateStudyLookup", "إضافة عنصر إلى قوائم الدراسات"),
            new("EditStudyLookup",   "تعديل عنصر في قوائم الدراسات"),
            new("DeleteStudyLookup", "حذف عنصر غير مستخدم من قوائم الدراسات"),

            new("ViewStudyRequests",  "عرض طلبات تجهيز الدراسة (طلبات فرعه)"),
            new("CreateStudyRequest", "تسجيل طلب تجهيز دراسة في فرعه"),
            new("EditStudyRequest",   "تعديل طلب تجهيز دراسة وتسجيله نهائياً (المسودة أو المرفوض، في فرعه)، وتسجيل الرقم الرسمي لطلب شفهي في أي مرحلة ما لم يُلغَ"),
            new("DeleteStudyRequest", "حذف طلب تجهيز دراسة ما زال مسودة (في فرعه)"),

            new("ViewStudyAssignments",  "عرض التكليفات الداخلية IPA (تكليفات طلبات فرعه)"),
            new("CreateStudyAssignment", "إصدار تكليف داخلي IPA لطلب معتمد في فرعه (تكليف دراسة الفرع الجغرافي لموظفي التنسيق والارتباط، وهو قسمه المتابع)"),
            new("EditStudyAssignment",   "تعديل تكليف داخلي وإرساله للاعتماد (المسودة أو المرفوض، في فرعه؛ تكليف الفرع الجغرافي لموظفي قسمه المتابع)"),
            new("DeleteStudyAssignment", "حذف تكليف داخلي ما زال مسودة (في فرعه؛ تكليف الفرع الجغرافي لموظفي قسمه المتابع)"),

            new("ViewStudyResponses",  "عرض إشعارات الرد على التكليف (ردود فرعه)"),
            new("CreateStudyResponse", "كتابة جزء القسم المتابع من إشعار الرد على تكليف معتمد (لموظفي القسم المتابع للتكليف)"),
            new("EditStudyResponse",   "تعديل جزء القسم المتابع من إشعار الرد وإرساله للاعتماد (المسودة أو المرفوض، لموظفي القسم المتابع للتكليف)"),
            new("EditStudyResponsePlanning", "تعديل جزء التخطيط وإدارة المشاريع من إشعار الرد (الموارد اللوجستية والكوادر والمدة) بعد توقيع القسم المتابع، في فرعه"),
            new("SetStudyPlanningOfficeDuration", "وضع «المدة اللازمة لإعداد الدراسة» بتقدير مكتب التخطيط في إشعار الرد (حقل منفصل، بعد توقيع القسم المتابع وقبل توقيع التخطيط، في فرعه — لمكتب التخطيط)"),
            new("DeleteStudyResponse", "حذف إشعار رد ما زال مسودة (في فرعه)"),

            new("ViewStudyDiwanTransactions",  "عرض معاملات الديوان DWN (معاملات فرعه)"),
            new("CreateStudyDiwanTransaction", "تسجيل الصادر إلى الديوان المركزي لرد معتمد: إنشاء معاملة الديوان (في فرعه)"),
            new("EditStudyDiwanTransaction",   "تعديل معاملة الديوان (الصادر ورقم الرد المركزي وتاريخه) وإرفاق صورة الكتاب وإرسالها إلى رئيس الفرع، وتسجيل صادر جديد بعد اعتماد الرد المعدّل (في فرعه)"),
            new("DeleteStudyDiwanTransaction", "حذف معاملة ديوان ما زالت مسودة في جولتها الأولى (في فرعه)"),
            new("HandleStudyDiwanRejection",   "استلام معاملة الديوان المرفوضة مركزياً وإحالتها: تعديل تخطيطي للرد أو تعديل فني يعيده إلى القسم المتابع مع السبب (في فرعه)"),

            new("ViewStudyStartOrders",  "عرض أوامر بدء الدراسة PIO (أوامر فرعه)"),
            new("CreateStudyStartOrder", "إصدار أمر بدء دراسة PIO من معاملة ديوان معتمدة بقرار موافقة مركزي (في فرعه؛ أمر بدء الفرع الجغرافي لموظفي التنسيق والارتباط)"),
            new("EditStudyStartOrder",   "تعديل أمر بدء الدراسة وإرساله للاعتماد (المسودة أو المرفوض، في فرعه؛ أمر بدء الفرع الجغرافي لموظفي التنسيق والارتباط)"),
            new("DeleteStudyStartOrder", "حذف أمر بدء ما زال مسودة (في فرعه؛ أمر بدء الفرع الجغرافي لموظفي التنسيق والارتباط)"),

            new("CancelStudyDocuments", "إلغاء مستندات الدراسات ومشاريعها في فرعه مع ذكر السبب، وإعادة تفعيل المشاريع الملغاة ذات أمر بدء معتمد"),

            // التواقيع: صلاحية لكل صفة موقّع
            new("SignStudyAsFollowingDepartment", "التوقيع بصفة القسم المتابع (التكليفات والردود التي قسمه هو المتابع فيها)"),
            new("SignStudyAsPlanning",            "التوقيع بصفة التخطيط وإدارة المشاريع (ردود فرعه)"),
            new("SignStudyAsBranchHead",          "التوقيع بصفة رئيس الفرع (التكليفات وإشعارات الرد قبل الديوان وأوامر البدء واعتماد ضبط الجودة في المشروع ومخططات التنفيذ الزمني)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان"),
            new("SignStudyAsSendingDepartment",   "التوقيع بصفة القسم المرسل في اعتماد المخططات الأولي (مخططات قسمه المعمارية)"),
            new("SignStudyAsDesignManagement",    "التوقيع بصفة إدارة التصميم في اعتماد المخططات الأولي، وأولاً على الجدول الزمني لتنفيذ المشروع لمشاريع المركزية (مشاريع فرعه)"),
            new("SignStudyAsQualityControl",      "التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي، واعتماد خطوة ضبط الجودة في المشروع بتوقيعه (ثم يوقّعها رئيس الفرع) أو إعادته إلى الأقسام، وأولاً على الجدول الزمني لتنفيذ المشروع لمشاريع الأفرع الجغرافية (مشاريع فرعه، لقسم ضبط الجودة)"),
            new("SignStudyAsProjectManagement",   "التوقيع بصفة إدارة المشاريع على الجدول الزمني لتنفيذ المشروع، قبل رئيس الفرع في المسارين (مشاريع فرعه)"),
            new("SignStudyAsCoordination",        "التوقيع بصفة التنسيق والارتباط في مشاريع الأفرع الجغرافية: على الجدول الزمني لتنفيذ المشروع بعد ضبط الجودة (مشاريع فرعه)"),

            new("ViewStudyProjects",  "عرض مشاريع الدراسات بأقسامها وفريقها ومراحلها ومهامها (مشاريع فرعه)"),
            new("ViewFullStudyProject",      "رؤية مشاريع فرعه كاملة: كل المراحل والمهام والمخطط الزمني والفريق والمرفقات والتواقيع وسجل النشاط (بلاها يرى ما يخص قسمه ومكتبه فقط؛ ومنسق المشروع يرى مشروعه كاملاً)"),
            new("ViewDepartmentStudyTasks",  "رؤية كل مهام قسمه في المشاريع: مراحل قسمه والمهام المسندة لقسمه أو مكاتبه أو موظفيه، وأعضاء فريق قسمه"),
            new("ViewOfficeStudyTasks",      "رؤية مهام مكتبه وموظفيه في المشاريع، وأعضاء فريق مكتبه"),
            new("CreateStudyProject", "إنشاء مشروع من أمر بدء معتمد في فرعه (مشروع الفرع الجغرافي لموظفي التنسيق والارتباط)"),
            new("EditStudyProject",   "تعديل بيانات مشروع، وإحالته إلى ضبط الجودة بعد إغلاق مراحل العمل (مشاريع فرعه)"),
            new("UploadStudyExecutionSchedule", "رفع الجدول الزمني لتنفيذ مشروع (ملف PDF وملف XML من Primavera P6 أو MS Project، كلاهما إلزامي) بعد اعتماد ضبط الجودة وتأكيد الخطوة لتبدأ تواقيع اعتماده ثم الطباعة والأرشفة (مشاريع فرعه — للتخطيط وإدارة المشاريع)"),
            new("ArchiveStudyProjectDrawings",  "الطباعة والأرشفة: عرض مخططات المشروع وملفاتها وطباعتها بعد اعتماد الجدول الزمني لتنفيذ المشروع، وتأكيد الخطوة ليصير المشروع بانتظار تأكيد تسليمه (مشاريع فرعه — لمكتب الطباعة والأرشفة)"),
            new("ConfirmStudyProjectHandover",  "تأكيد تسليم المشروع بعد الطباعة والأرشفة فيكتمل، مركزياً كان أو جغرافياً (مشاريع فرعه — للديوان والتنسيق والارتباط)"),
            new("ReopenStudyProject",           "إعادة فتح مشروع مسلَّم كإصدار جديد (V2…) بسبب: يعود إلى مراحل العمل للأقسام المشاركة ثم ضبط الجودة، ويكتمل بتوقيع رئيس الفرع على اعتماد الجودة (مشاريع فرعه)"),
            new("FollowStudyProjects",          "متابعة مشاريع فرعه من إنشائها حتى تسليمها: إشعار عند كل محطة (الفريق والمراحل والجودة والجدول الزمني لتنفيذ المشروع والطباعة والأرشفة والتسليم)، في المسارين — لإدارة المشاريع"),
            new("DeleteStudyProject", "حذف مشروع لا مهام ولا مخططات ولا مرفقات له (مشاريع فرعه)"),
            new("AddStudyProjectDepartment",    "إضافة قسم مشارك إلى مشروع (مشاريع فرعه)"),
            new("RemoveStudyProjectDepartment", "إزالة قسم مشارك لا أعضاء ولا مهام له من مشروع (مشاريع فرعه)"),
            new("AddStudyProjectMember",    "تعيين موظفي قسمه في فريق مشروع يشارك فيه قسمه"),
            new("RemoveStudyProjectMember", "إزالة موظفي قسمه من فريق مشروع يشارك فيه قسمه"),

            new("CreateStudyStage", "إضافة مرحلة عمل إلى مشروع (مشاريع فرعه: مشروع الفرع الجغرافي لقسم التنسيق والارتباط وحده، ومشروع المركزية لغيره)"),
            new("EditStudyStage",   "تعديل مراحل العمل في المشروع وترتيبها وأوزانها (مشاريع فرعه: مشروع الفرع الجغرافي لقسم التنسيق والارتباط وحده، ومشروع المركزية لغيره)"),
            new("DeleteStudyStage", "حذف مرحلة عمل لا مهام لها (مشاريع فرعه: مشروع الفرع الجغرافي لقسم التنسيق والارتباط وحده، ومشروع المركزية لغيره)"),
            new("CloseStudyStage",  "إغلاق مرحلة مشروع أو إعادة فتحها بالترتيب (مشاريع فرعه: مشروع الفرع الجغرافي لقسم التنسيق والارتباط وحده، ومشروع المركزية لغيره)"),

            new("CreateStudyTask",         "إضافة مهمة في مرحلة يتولاها قسمه لقسم مشارك أو مكتب منه أو عضو في الفريق (مشاريع فرعه: مشروع الفرع الجغرافي لقسم التنسيق والارتباط وحده، ومشروع المركزية لغيره)"),
            new("EditStudyTask",           "تعديل مهام المراحل التي يتولاها قسمه (مشاريع فرعه: مشروع الفرع الجغرافي لقسم التنسيق والارتباط وحده، ومشروع المركزية لغيره)"),
            new("DeleteStudyTask",         "حذف مهمة من مرحلة يتولاها قسمه (مشاريع فرعه: مشروع الفرع الجغرافي لقسم التنسيق والارتباط وحده، ومشروع المركزية لغيره)"),
            new("UpdateStudyTaskProgress", "تحديث إنجاز مهام المشاريع المسندة إليه أو إلى مكتبه أو قسمه"),

            new("ViewStudyDrawings",  "عرض مخططات المشاريع ونسخها واعتماداتها (مشاريع فرعه)"),
            new("CreateStudyDrawing", "إضافة مخطط لمشروع من فرعه باسم قسمه؛ مخططات مشاريع الأفرع الجغرافية يرفعها قسم التنسيق والارتباط وحده كما وردت فتُسجَّل معتمدة"),
            new("EditStudyDrawing",   "تعديل مخططات قسمه"),
            new("DeleteStudyDrawing", "حذف مخطط من مخططات قسمه لا نسخ له"),
            new("ReviewStudyDrawing", "مراجعة المخططات غير المعمارية واعتمادها أو رفضها (مشاريع فرعه)"),

            new("CreateArchitecturalVersion", "إضافة نسخة (Draft-N) لمخطط معماري من مخططات قسمه"),
            new("EditArchitecturalVersion",   "تعديل نسخة مخطط معماري من مخططات قسمه قبل اعتمادها (ونسخ مشاريع الأفرع الجغرافية المعتمدة عند رفعها ما دام المشروع جارياً)"),
            new("DeleteArchitecturalVersion", "حذف نسخة مخطط معماري لا اعتماد لها (مخططات قسمه)"),

            new("CreateDesignApproval", "إصدار اعتماد المخططات الأولي CDA لنسخة معمارية (مشاريع فرعه)"),
            new("EditDesignApproval",   "تعديل اعتماد المخططات الأولي قبل أول توقيع (مشاريع فرعه)"),
            new("DeleteDesignApproval", "حذف اعتماد المخططات الأولي قبل أول توقيع (مشاريع فرعه)"),

            new("ViewStudyActivityLog", "عرض سجل الدراسة: من فعل ماذا ومتى من الطلب حتى إغلاق المشروع (دراسات فرعه)"),
            new("ViewStudyDashboard", "عرض لوحة مؤشرات الدراسات: مراحل الدراسات وتوزعها على أفرع الدراسة والكلفة التقديرية (دراسات فرعه)"),

            new("PrintStudyDocuments", "طباعة مستندات الدراسات (الطلب والتكليف والرد ومعاملة الديوان وأمر البدء واعتماد المخططات) بشرط صلاحية عرض المستند نفسه (دراسات فرعه)"),

            // ════════ فرع الإشراف الهندسي (2026-12-26؛ حدّ كل صلاحية = مشاريع فرعه، والمؤسسة كلها لنظرة المؤسسة، إلا ما ذُكر) ════════
            new("ViewSupervisionSettings", "عرض إعدادات الإشراف: النسب والمدد الافتراضية (فرعه)"),
            new("EditSupervisionSettings", "تعديل إعدادات الإشراف: الغرامة والتأمين والمحتجز وحد أوامر التغيير ومهل التنبيه — تُنسخ إلى العقود الجديدة ولا تغيّر القائمة (فرعه)"),
            new("ViewSupervisionExecutingBranches", "عرض قائمة الأفرع التنفيذية (قائمة فرعه)"),
            new("CreateSupervisionExecutingBranch", "إضافة فرع تنفيذي إلى القائمة (قائمة فرعه)"),
            new("EditSupervisionExecutingBranch",   "تعديل اسم فرع تنفيذي أو تعطيله (قائمة فرعه)"),
            new("DeleteSupervisionExecutingBranch", "حذف فرع تنفيذي غير مستعمل في أي مشروع إشراف (قائمة فرعه)"),

            // المقاولون: سجل مشترك بين الأفرع كسجل المواقع، فالحرمان من التعاقد يسري على الجميع — الحد: السجل كله
            new("ViewSupervisionContractors",  "عرض سجل المقاولين والاستشاريين والمزوّدين ومرفقاتهم (السجل المشترك كله)"),
            new("CreateSupervisionContractor", "إضافة مقاول أو استشاري أو مزوّد إلى السجل المشترك"),
            new("EditSupervisionContractor",   "تعديل بيانات مقاول ومرفقاته (السجل المشترك كله)"),
            new("DeleteSupervisionContractor", "حذف مقاول لا عقد له (السجل المشترك كله)"),
            new("ChangeSupervisionContractorStatus", "إيقاف مقاول أو حرمانه من التعاقد أو إعادة تفعيله، بسبب وقرار (السجل المشترك كله)"),

            // الدراسات المسلَّمة: الصلاحيتان الوحيدتان اللتان تعبران إلى فرع الدراسات، قراءة فقط وبلا كلف ولا مراسلات
            new("ViewStudiesReadyForExecution", "عرض الدراسات المسلَّمة الجاهزة للتنفيذ: كود كل دراسة مكتملة لم يُفتح لها مشروع إشراف واسمها وجهتها وموقعها (كل أفرع الدراسات)"),
            new("ViewSupervisionStudyFiles",    "عرض ملف الدراسة من مشروع الإشراف: المخططات المطبوعة وملفاتها والجدول الزمني لتنفيذ المشروع وتقرير ضبط الجودة، بلا كلف ولا مراسلات (مشاريع إشراف فرعه)"),

            new("ViewSupervisionProjects",  "عرض مشاريع الإشراف (مشاريع فرعه)"),
            new("CreateSupervisionProject", "فتح مشروع إشراف بعد وصول أمر التنفيذ، من دراسة مسلَّمة أو لمشروع قائم بلا دراسة، واستلام إشعار تسليم الدراسات (لفرعه)"),
            new("EditSupervisionProject",   "تعديل بيانات مشروع إشراف ومتابعه ومرفقاته (مشاريع فرعه)"),
            new("DeleteSupervisionProject", "حذف مشروع إشراف بلا عقود ولا جدول كميات ولا وثائق ولا مرفقات (مشاريع فرعه)"),
            new("ChangeSupervisionProjectStatus", "تعليق مشروع إشراف أو إكماله أو إلغاؤه أو إعادته إلى جارٍ، بسبب يُسجَّل (مشاريع فرعه)"),

            new("ViewSupervisionBoqs",   "عرض جداول الكميات ونسخها دون الأسعار التقديرية (مشاريع فرعه)"),
            new("ViewSupervisionEstimatedPrices", "رؤية الأسعار التقديرية في جدول الكميات (مشاريع فرعه)"),
            new("ImportSupervisionBoq",  "إضافة نسخة من جدول الكميات باستيراد Excel أو بالإدخال (مشاريع فرعه)"),
            new("DeleteSupervisionBoq",  "حذف نسخة من جدول الكميات لا بنود عقد مربوطة بها (مشاريع فرعه)"),
            new("ExportSupervisionBoq",  "تنزيل جدول الكميات Excel — يُسجَّل في سجل التقارير، والأسعار التقديرية لمن يملك صلاحية رؤيتها (مشاريع فرعه)"),

            new("ViewSupervisionContracts",  "عرض عقود الإشراف وبنودها وأسعارها (مشاريع فرعه)"),
            new("CreateSupervisionContract", "إضافة عقد مع مقاول إلى مشروع إشراف (مشاريع فرعه)"),
            new("EditSupervisionContract",   "تعديل عقد قيد الإعداد وبنوده، ومرفقات العقود، واستلام تنبيهات مدة العقد ومباشرته وانتهائه حين لا متابع للمشروع (مشاريع فرعه)"),
            new("DeleteSupervisionContract", "حذف عقد قيد الإعداد بلا كفالات ولا وثائق ولا مرفقات (مشاريع فرعه)"),
            new("SignSupervisionContract",   "تسجيل توقيع العقد ثم تصديقه، وإعادته إلى الإعداد بسبب قبل المباشرة (مشاريع فرعه)"),
            new("CloseSupervisionContract",  "إلغاء عقد لم يُباشَر أو فسخ عقد موقّع، بسبب (مشاريع فرعه)"),

            new("ViewSupervisionGuarantees",  "عرض تأمينات العقود وكفالاتها (مشاريع فرعه)"),
            new("CreateSupervisionGuarantee", "إضافة تأمين أو كفالة إلى عقد (مشاريع فرعه)"),
            new("EditSupervisionGuarantee",   "تعديل كفالة محجوزة أو تمديدها، ومرفقات الكفالات، واستلام تنبيه انتهائها حين لا متابع للمشروع (مشاريع فرعه)"),
            new("DeleteSupervisionGuarantee", "حذف كفالة محجوزة أُدخلت خطأً (مشاريع فرعه)"),
            new("DecideSupervisionGuarantee", "الإفراج عن كفالة أو مصادرتها أو التراجع عن القرار، بتاريخه وسببه (مشاريع فرعه)"),

            // وثائق الموقع: ورق موقّع يُؤرشف. للزيارات والكميات والمواد صلاحياتها، وما عداها «وثائق»
            new("ViewSupervisionDocuments",   "عرض وثائق الإشراف: لجان التنفيذ واستلام المواقع وأوامر المباشرة وكتب انتهاء الأعمال وكتب الأرشيف (مشاريع فرعه)"),
            new("CreateSupervisionDocument",  "إضافة مسودة وثيقة إشراف (مشاريع فرعه)"),
            new("EditSupervisionDocument",    "تعديل مسودة وثيقة إشراف، ومرفقات الوثائق (مشاريع فرعه)"),
            new("DeleteSupervisionDocument",  "حذف مسودة وثيقة إشراف بلا مرفقات (مشاريع فرعه)"),
            new("ArchiveSupervisionDocument", "أرشفة وثيقة موقّعة من أي نوع يراه وتثبيت أثرها على العقد (المباشرة وانتهاء الأعمال والكميات)، وإعادتها إلى مسودة بسبب (مشاريع فرعه)"),

            new("ViewSupervisionVisits",  "عرض الزيارات الميدانية وسجل ملاحظاتها (مشاريع فرعه)"),
            new("CreateSupervisionVisit", "تسجيل زيارة ميدانية ومن يخرج إليها قبل الخروج (مشاريع فرعه)"),
            new("EditSupervisionVisit",   "تعديل زيارة لم تُؤرشف وإدخال نتائجها أياً كان من خرج إليها، وإلغاء زيارة لم تتم، ومرفقات الزيارات، واستلام تنبيهات الزيارات والملاحظات حين لا متابع للمشروع (مشاريع فرعه)"),
            new("DeleteSupervisionVisit", "حذف مسودة زيارة بلا مرفقات وملاحظاتها التي لم تتابعها زيارة أخرى (مشاريع فرعه)"),
            new("EnterSupervisionVisitResults", "عرض الزيارات المسجّلة باسمه وإدخال نتائجها ومرفقاتها بعد العودة (زياراته وحدها)"),

            new("ViewSupervisionQuantities",       "عرض محاضر حصر الكميات وملخص المنفَّذ من بنود العقود وقيمته، واستلام تنبيه بلوغ الكميات 80% حين لا متابع للمشروع (مشاريع فرعه)"),
            new("CreateSupervisionQuantityReport", "إضافة محضر حصر كميات (مشاريع فرعه)"),
            new("EditSupervisionQuantityReport",   "تعديل مسودة محضر حصر واستيراد بنوده من Excel، ومرفقاته (مشاريع فرعه)"),
            new("DeleteSupervisionQuantityReport", "حذف مسودة محضر حصر بلا مرفقات (مشاريع فرعه)"),

            new("ViewSupervisionMaterials",        "عرض تقارير مطابقة مواد المستودع وأسعار فروقها (مشاريع فرعه)"),
            new("CreateSupervisionMaterialReport", "إضافة تقرير مطابقة مواد (مشاريع فرعه)"),
            new("EditSupervisionMaterialReport",   "تعديل مسودة تقرير مطابقة مواد واستيراد موادها من Excel، ومرفقاته (مشاريع فرعه)"),
            new("DeleteSupervisionMaterialReport", "حذف مسودة تقرير مطابقة مواد بلا مرفقات (مشاريع فرعه)"),

            new("ViewSupervisionActivityLog", "عرض سجل نشاط الإشراف: من فعل ماذا ومتى (مشاريع فرعه، وسجل المقاولين لمن يراه)"),
        ];

        /// <summary>
        /// صلاحيات تغيّر بنية الفروع — لا يمنحها إلا السوبر ادمن (منع تصعيد الصلاحيات:
        /// من يدير المستخدمين أو الأدوار داخل فرعه لا يستطيع منح نفسه أو غيره التحكم بالفروع).
        /// </summary>
        public static bool IsBranchManagement(string permissionName) =>
            permissionName is "CreateBranch" or "EditBranch" or "DeleteBranch";

        /// <summary>
        /// سياسات "أيّ من" لواجهات تقبل أكثر من صلاحية (لا صفوف لها في قاعدة البيانات): من يملك واحدة منها يدخل،
        /// وحدّ كل صلاحية على السجلات يطبّقه الـ handler. مدير النظام يملك كل الصلاحيات فيمرّ دائماً.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string[]> AnyOf = new Dictionary<string, string[]>
        {
            ["AnyDepartmentDashboard"] = ["ViewBranchDashboard", "ViewDepartmentDashboard"],
            ["AnyOfficeDashboard"] = ["ViewBranchDashboard", "ViewDepartmentDashboard", "ViewOfficeDashboard"],
            ["AnyVacationView"] = ["ViewVacations", "ViewDepartmentVacations", "ViewBranchVacations", "ApproveVacationFirst", "ApproveVacationFinal"],
            ["AnyVacationApprove"] = ["ApproveVacationFirst", "ApproveVacationFinal"],
            ["AnyVacationStats"] = ["ViewDepartmentVacations", "ViewBranchVacations"],
            ["AnyMaintenanceAssign"] = ["AssignMaintenanceRequest", "AssignMaintenanceTask"],
            ["AnyMaintenanceRequestWrite"] = ["CreateMaintenanceRequest", "EditMaintenanceRequest"],
            // توثيق الأجهزة: من يضيف أو يعدّل أو يحذف يرى ما يعمل عليه
            ["AnyDeviceView"] = ["ViewDevices", "ViewBranchDevices", "CreateDevice", "EditDevice", "DeleteDevice"],
            // قراءة سجل المواقع: لمن يدير المواقع، ولمن يوثّق الأجهزة أو يسجّل معلومات الطبقات (يختار الموقع في النموذج)
            // قراءة طبقات فرعي وحقولها: لمن يديرها، ولمن يعمل على سجلاتها (يحتاج حقول الطبقة)
            ["AnyMapLayerRead"] = ["ViewMapLayers", "CreateMapLayer", "EditMapLayer", "DeleteMapLayer",
                "ViewDepartmentMapEntries", "ViewBranchMapEntries", "CreateMapEntry", "EditMapEntry", "DeleteMapEntry"],
            ["AnyMapEntryView"] = ["ViewDepartmentMapEntries", "ViewBranchMapEntries", "CreateMapEntry", "EditMapEntry", "DeleteMapEntry"],
            // رفع ملفات حقول «ملفات» (معلّقة حتى حفظ السجل): لمن يضيف السجلات أو يعدّلها
            ["AnyMapEntryWrite"] = ["CreateMapEntry", "EditMapEntry"],
            // مركز التقارير: من يملك صلاحية سحب أي تقرير يفتح المركز، وصلاحية كل تقرير يفحصها الـ handler
            ["AnyReportExport"] = ["ExportVacationsReport", "ExportVacationUsageReport", "ExportUsersReport", "ExportStructureReport",
                "ExportMaintenanceRequestsReport", "ExportTechniciansReport", "ExportSparePartMovementsReport", "ExportSparePartStockReport",
                "ExportInstallationsReport", "ExportSitesReport", "ExportMapEntriesReport",
                "ExportStudyRequestsReport", "ExportStalledStudiesReport", "ExportStudyProjectsReport", "ExportStudyLateStagesReport",
                "ExportStudySignaturesReport", "ExportStudyCostsReport",
                "ExportStudyAssignmentDeadlinesReport", "ExportStudyBuildingsReport", "ExportStudyResourcesReport", "ExportStudyRecommendationsReport",
                "ExportStudyDiwanReport", "ExportStudyQualityReport", "ExportStudyDeliveredReport", "ExportStudyTaskLoadReport", "ExportStudyDrawingsReport"],
            // فرع الدراسات: التوقيع بأي صفة، والقراءة المشتركة (المرفقات والتواقيع والسجل) لمن يرى أي مستند
            ["AnyStudySign"] = ["SignStudyAsFollowingDepartment", "SignStudyAsPlanning", "SignStudyAsBranchHead",
                "SignStudyAsSendingDepartment", "SignStudyAsDesignManagement", "SignStudyAsQualityControl", "SignStudyAsProjectManagement",
                "SignStudyAsCoordination"],
            ["AnyStudyView"] = ["ViewStudyRequests", "ViewStudyAssignments", "ViewStudyResponses", "ViewStudyDiwanTransactions", "ViewStudyStartOrders",
                "ViewStudyProjects", "ViewStudyDrawings", "ViewStudyActivityLog", "ArchiveStudyProjectDrawings"],
            // صفحة الطباعة والأرشفة: من يرى المخططات ومكتب الطباعة والأرشفة
            ["AnyStudyArchiveView"] = ["ViewStudyDrawings", "ArchiveStudyProjectDrawings"],
            ["AnyStudyTaskView"] = ["ViewStudyProjects", "UpdateStudyTaskProgress"],
            // ملف تقرير ضبط الجودة: من يرى المشروع أو مهمته، ومن يرى صفحة الطباعة والأرشفة (الحدّ في المعالج)
            ["AnyStudyQualityReportView"] = ["ViewStudyProjects", "UpdateStudyTaskProgress", "ViewStudyDrawings", "ArchiveStudyProjectDrawings"],
            ["AnyStudyAssignmentWrite"] = ["CreateStudyAssignment", "EditStudyAssignment"],
            // الجهات المستفيدة: لمن يديرها، ولمن يختارها في طلب دراسة أو مشروع إشراف (الجهة المالكة من القائمة نفسها)
            ["AnyStudyBeneficiaryPick"] = ["ViewStudyLookups", "CreateStudyLookup", "EditStudyLookup", "DeleteStudyLookup",
                "CreateStudyRequest", "EditStudyRequest", "CreateSupervisionProject", "EditSupervisionProject"],
            // أفرع الدراسات (المركزية والجغرافية): لمن يديرها، ولمن يختار فرع الدراسة في الطلب أو يصفّي به الطلبات والمشاريع
            ["AnyStudyBranchPick"] = ["ViewStudyLookups", "CreateStudyLookup", "EditStudyLookup", "DeleteStudyLookup",
                "CreateStudyRequest", "EditStudyRequest", "ViewStudyRequests", "ViewStudyProjects"],
            // قائمة موظفي فرع الدراسة (بلا بيانات حساسة): لمن يختار منسق المشروع أو المهندسين أو أعضاء الفريق
            ["AnyStudyEmployeePick"] = ["CreateStudyResponse", "EditStudyResponse", "CreateStudyStartOrder", "EditStudyStartOrder",
                "EditStudyProject", "AddStudyProjectMember"],
            // رؤساء التنسيق والارتباط وأقسامهم: من يصدر التكليف (القسم المتابع لدراسة الفرع الجغرافي) ومن يختار منسق مشروعه
            ["AnyStudyCoordinationPick"] = ["CreateStudyAssignment", "EditStudyAssignment",
                "CreateStudyResponse", "EditStudyResponse", "CreateStudyStartOrder", "EditStudyStartOrder",
                "EditStudyProject", "AddStudyProjectMember"],
            // رفع مرفق أو حذفه: بصلاحية تعديل صاحبه (يفحصها الـ handler)
            ["AnyStudyAttachmentWrite"] = ["EditStudyRequest", "EditStudyAssignment", "EditStudyResponse", "EditStudyDiwanTransaction", "EditStudyStartOrder",
                "EditStudyProject", "EditStudyDrawing", "EditArchitecturalVersion"],
            // سجل المواقع المشترك (قراءة بيانات الموقع الأساسية): مديرو المواقع، موثّقو الأجهزة، مسجّلو طبقات الفرع،
            // ومن يرى مشاريع الدراسات أو الإشراف (صفحة الموقع تعرض له بطاقتها وحدها) أو يكتب طلب دراسة أو مشروع إشراف (يختار الموقع). تفاصيل كل بطاقة تبقى بصلاحياتها.
            ["AnySiteView"] = ["ViewSites", "CreateSite", "EditSite", "DeleteSite", "ViewDevices", "ViewBranchDevices", "CreateDevice", "EditDevice", "DeleteDevice",
                "ViewDepartmentMapEntries", "ViewBranchMapEntries", "CreateMapEntry", "EditMapEntry", "DeleteMapEntry",
                "ViewStudyProjects", "CreateStudyRequest", "EditStudyRequest",
                "ViewSupervisionProjects", "CreateSupervisionProject", "EditSupervisionProject"],
            // فرع الإشراف: القراءة المشتركة (المرفقات والقيم) لمن يرى أي سجل، ورفع مرفق أو حذفه بصلاحية تعديل صاحبه (يفحصها الـ handler)
            ["AnySupervisionView"] = ["ViewSupervisionProjects", "ViewSupervisionContracts", "ViewSupervisionContractors", "ViewSupervisionGuarantees",
                "ViewSupervisionDocuments", "ViewSupervisionVisits", "EnterSupervisionVisitResults", "ViewSupervisionQuantities", "ViewSupervisionMaterials"],
            ["AnySupervisionAttachmentWrite"] = ["EditSupervisionProject", "EditSupervisionContract", "EditSupervisionContractor", "EditSupervisionGuarantee",
                "EditSupervisionDocument", "EditSupervisionVisit", "EnterSupervisionVisitResults", "EditSupervisionQuantityReport", "EditSupervisionMaterialReport"],
            // قائمة الوثائق بكل أنواعها: كلٌّ يرى أنواع صلاحياته (يفحصها الـ handler)
            ["AnySupervisionDocumentView"] = ["ViewSupervisionDocuments", "ViewSupervisionVisits", "ViewSupervisionQuantities", "ViewSupervisionMaterials"],
            // الزيارات: من يراها كلها، ومن يُدخل نتائج زياراته هو (يرى زياراته وحدها)
            ["AnySupervisionVisitView"] = ["ViewSupervisionVisits", "EnterSupervisionVisitResults"],
            ["AnySupervisionVisitResults"] = ["EditSupervisionVisit", "EnterSupervisionVisitResults"],
            ["AnySupervisionReadyStudies"] = ["ViewStudiesReadyForExecution", "CreateSupervisionProject"],
            // قوائم نماذج الإشراف: موظفو الفرع (المتابع ومن على الوثائق والزيارات)، والأفرع التنفيذية، والمقاولون، والإعدادات الافتراضية لنموذج العقد
            ["AnySupervisionEmployeePick"] = ["CreateSupervisionProject", "EditSupervisionProject", "CreateSupervisionDocument", "EditSupervisionDocument",
                "CreateSupervisionVisit", "EditSupervisionVisit", "EnterSupervisionVisitResults", "CreateSupervisionQuantityReport", "EditSupervisionQuantityReport",
                "CreateSupervisionMaterialReport", "EditSupervisionMaterialReport"],
            ["AnySupervisionExecutingBranchPick"] = ["ViewSupervisionExecutingBranches", "CreateSupervisionExecutingBranch", "EditSupervisionExecutingBranch",
                "DeleteSupervisionExecutingBranch", "ViewSupervisionProjects", "CreateSupervisionProject", "EditSupervisionProject"],
            ["AnySupervisionContractorPick"] = ["ViewSupervisionContractors", "CreateSupervisionContractor", "EditSupervisionContractor",
                "DeleteSupervisionContractor", "ChangeSupervisionContractorStatus", "CreateSupervisionContract", "EditSupervisionContract"],
            ["AnySupervisionSettingsRead"] = ["ViewSupervisionSettings", "EditSupervisionSettings", "CreateSupervisionContract", "EditSupervisionContract"],
            // قالب Excel واحد لجدول الكميات ولبنود العقد
            ["AnySupervisionItemsImport"] = ["ImportSupervisionBoq", "CreateSupervisionContract", "EditSupervisionContract"],
        };

        // أسماء الصلاحيات التي تفحصها الـ handlers نفسها (لتحديد السجلات) — ثوابت بدل نصوص متكررة
        public const string ViewVacations = "ViewVacations";
        public const string ViewDepartmentVacations = "ViewDepartmentVacations";
        public const string ViewBranchVacations = "ViewBranchVacations";
        public const string ApproveVacationFirst = "ApproveVacationFirst";
        public const string ApproveVacationFinal = "ApproveVacationFinal";
        public const string ViewBranchDashboard = "ViewBranchDashboard";
        public const string ViewDepartmentDashboard = "ViewDepartmentDashboard";
        public const string ViewOfficeDashboard = "ViewOfficeDashboard";
        public const string ViewBranchMap = "ViewBranchMap";
        public const string ViewBranchDevices = "ViewBranchDevices";
        public const string ViewBranchMapEntries = "ViewBranchMapEntries";
        public const string ViewTaskBoard = "ViewTaskBoard";
        public const string AssignTaskToDepartment = "AssignTaskToDepartment";
        public const string AssignTaskToOffice = "AssignTaskToOffice";
        public const string AssignTaskToUser = "AssignTaskToUser";
        public const string HandleUnitTasks = "HandleUnitTasks";
        public const string ViewTaskStats = "ViewTaskStats";
        public const string ViewDepartmentMaintenance = "ViewDepartmentMaintenance";
        public const string ChangeMaintenanceStatus = "ChangeMaintenanceStatus";
        public const string ViewMaintenanceStats = "ViewMaintenanceStats";
        public const string ToggleUserActive = "ToggleUserActive";
        public const string ViewOrganizationDashboard = "ViewOrganizationDashboard";
        public const string ViewMyDashboard = "ViewMyDashboard";
        public const string ViewNotifications = "ViewNotifications";
        public const string SignMaintenanceReceipt = "SignMaintenanceReceipt";
        public const string IssueSparePart = "IssueSparePart";
        public const string ReceiveSpareParts = "ReceiveSpareParts";
    }
}

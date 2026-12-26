using Application.DTOs.Request.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Notifications;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Interfaces.CentralStudies
{
    /// <summary>المشاريع وأقسامها المشاركة وفريقها</summary>
    public interface IStudyProjectService
    {
        /// <summary>مع الطلب وفرع الدراسة (المسار) وأمر البدء إن وُجد والفرع والمدير والمراحل ومهامها — بلا الفريق (GetTeamAsync)</summary>
        Task<StudyProject?> GetByIdAsync(int id);
        /// <summary>الأقسام المشاركة وأعضاؤها بأسمائهم فقط (إسقاط مباشر بلا تحميل المستخدمين)</summary>
        /// <param name="limit">بلا حدّ = كل الأقسام وأعضائها؛ وإلا صف قسم المستخدم بأعضاء حدّه فقط</param>
        Task<List<Application.DTOs.Response.CentralStudies.ProjectDepartmentDto>> GetTeamAsync(int projectId, TeamLimit? limit = null);
        /// <summary>مدير المشروع ورقمه لدراسة (طلب) — لحدّ سجل النشاط؛ null إن لم يُنشأ مشروع بعد</summary>
        Task<(int Id, int? ManagerUserId)?> GetBriefByRequestAsync(int requestId);
        /// <summary>
        /// بحث المشاريع كـ DTO جاهز (الأعلام يضعها المعالج): إسقاطات مسطّحة بالأعمدة المطلوبة فقط بلا تحميل كيانات User ولا المهام
        /// ولا ترتيب لصفوف عريضة في SQL — الاستعلام بـ Include كان يطلب نحو 11 MB ذاكرة تنفيذ حتى لصفحة من 3 مشاريع.
        /// </summary>
        Task<(List<Application.DTOs.Response.CentralStudies.StudyProjectDto> Items, int Total)> SearchAsync(StudyDocumentFilterDto filter, int? branchLimit, int page, int pageSize);
        Task<bool> ExistsForStartOrderAsync(int startOrderId);
        /// <summary>للطلب مشروع (بأي حالة) — مشروع واحد لكل طلب</summary>
        Task<bool> ExistsForRequestAsync(int requestId);
        Task<bool> CodeExistsAsync(string code, int? excludeId = null);
        /// <summary>للمشروع مهام أو مخططات أو مرفقات أو ملفات الجدول الزمني لتنفيذ المشروع (لا يُحذف)</summary>
        Task<bool> HasContentAsync(int projectId);

        /// <summary>ملفا الجدول الزمني لتنفيذ المشروع (PDF ثم XML) باسم من رفعهما</summary>
        Task<List<Application.DTOs.Response.CentralStudies.StudyScheduleFileDto>> GetScheduleFilesAsync(int projectId);
        /// <summary>ملف المخطط من نوعه (متتبَّع: الاستبدال يحدّث السطر نفسه)</summary>
        Task<StudyScheduleFile?> GetScheduleFileAsync(int projectId, StudyScheduleFileKind kind);
        /// <summary>يضيف السطر إن كان جديداً ثم يحفظ (ملفان من النوع نفسه في اللحظة نفسها = 400 من الفهرس الفريد)</summary>
        Task SaveScheduleFileAsync(StudyScheduleFile file);

        /// <summary>تقارير ضبط الجودة كلها (جولة لكل سطر) باسم من رفعها، الأحدث أولاً</summary>
        Task<List<Application.DTOs.Response.CentralStudies.StudyQualityReportDto>> GetQualityReportsAsync(int projectId);
        /// <summary>تقرير جولة الجودة (متتبَّع: الاستبدال في الجولة نفسها يحدّث سطرها)</summary>
        Task<StudyQualityReport?> GetQualityReportAsync(int projectId, DateTime referredAt);
        Task<StudyQualityReport?> GetQualityReportByIdAsync(int id);
        /// <summary>يضيف السطر إن كان جديداً ثم يحفظ مع ما تغيّر في السياق (المهمة ومرحلتها)</summary>
        Task SaveQualityReportAsync(StudyQualityReport report);
        /// <summary>رقم الطلب جذر الدراسة (لسجل الدراسة)</summary>
        Task<int> GetRequestIdAsync(int projectId);
        /// <summary>مسار المشروع (من فرع دراسة طلبه) — لقاعدة إدارة الخطة دون تحميل الطلب</summary>
        Task<StudyTrack> GetTrackAsync(int projectId);
        /// <summary>فرع دراسة المشروع (مساره واسمه) دون تحميل الطلب — لمخططات الأفرع الجغرافية</summary>
        Task<(StudyTrack Track, string Name)> GetStudyBranchAsync(int projectId);

        /// <summary>إصدارات المشروع المسلَّم (الأحدث أولاً) باسم من أعاد الفتح</summary>
        Task<List<Application.DTOs.Response.CentralStudies.StudyProjectRevisionDto>> GetRevisionsAsync(int projectId);
        /// <summary>يضيف سطر الإصدار إلى السياق (يحفظه حفظ المشروع التالي)</summary>
        void AddRevision(StudyProjectRevision revision);
        /// <summary>اكتمال الإصدار (يحفظه حفظ المشروع التالي)</summary>
        Task CompleteRevisionAsync(int projectId, int version, DateTime at);

        /// <summary>تعديلات تواريخ النهاية في المشروع (الأحدث أولاً) باسم من عدّلها</summary>
        Task<List<Application.DTOs.Response.CentralStudies.StudyEndDateChangeDto>> GetEndDateChangesAsync(int projectId);
        /// <summary>يضيف سطر التعديل إلى السياق (يحفظه حفظ المشروع أو المرحلة أو المهمة التالي)</summary>
        void AddEndDateChange(StudyEndDateChange change);

        /// <summary>المشاريع الجارية بنسب إنجازها (إسقاطات مسطّحة) — للتذكيرات الدورية</summary>
        Task<List<StudyProjectReminderRow>> GetReminderRowsAsync();
        /// <summary>يسجّل ما أُرسل من التذكيرات (null = بلا تغيير) دون تحميل المشروع</summary>
        Task MarkRemindersAsync(int projectId, DateTime? endIn14, DateTime? endIn3, DateTime? progress80);

        Task<StudyProject> AddAsync(StudyProject project);
        Task UpdateAsync(StudyProject project, byte[]? expectedRowVersion = null);
        Task ReactivateAsync(StudyProject project, StudyActivityLog activity, IReadOnlyCollection<Notification> notifications, CancellationToken ct);
        Task<(List<int> AssigneeIds, List<int> DepartmentIds)> GetOpenTaskRecipientsAsync(int projectId, CancellationToken ct);
        Task DeleteAsync(StudyProject project);

        /// <summary>مشاركة قسم مع المشروع وأعضائها</summary>
        Task<ProjectDepartment?> GetProjectDepartmentAsync(int id);
        Task<bool> DepartmentParticipatesAsync(int projectId, int departmentId);
        /// <summary>مهام المشروع المسندة إلى القسم أو أحد مكاتبه</summary>
        Task<bool> HasTasksForDepartmentAsync(int projectId, int departmentId);
        Task<bool> IsMemberAsync(int projectId, int userId);
        /// <summary>عضو في فريق المشروع وقسمه في حسابه هو القسم المعطى (لحصر إسناد مهام المرحلة بقسمها)</summary>
        Task<bool> IsMemberOfDepartmentAsync(int projectId, int userId, int departmentId);
        /// <summary>للعضو مهام في المشروع (لا يُزال قبل نقلها)</summary>
        Task<bool> HasTasksForUserAsync(int projectId, int userId);
        /// <summary>مكاتب الأقسام المعطاة (لتفاصيل المشروع: هدف «مكتب» في المهمة)</summary>
        Task<List<Domain.Entities.Organization.Office>> GetOfficesOfDepartmentsAsync(IEnumerable<int> departmentIds);
        Task AddProjectDepartmentAsync(ProjectDepartment projectDepartment);
        Task RemoveProjectDepartmentAsync(ProjectDepartment projectDepartment);
        Task AddMemberAsync(ProjectMember member);
        Task RemoveMemberAsync(ProjectMember member);

        Task SaveAsync();
    }
}

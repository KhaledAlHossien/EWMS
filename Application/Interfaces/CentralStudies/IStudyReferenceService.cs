namespace Application.Interfaces.CentralStudies
{
    /// <summary>حراسة الحذف: هل يرتبط مستخدم/قسم/مكتب/فرع/موقع بسجلات فرع الدراسات (العلاقات Restrict)</summary>
    public interface IStudyReferenceService
    {
        Task<bool> ExistsForUserAsync(int userId);
        Task<bool> ExistsForDepartmentAsync(int departmentId);
        Task<bool> ExistsForOfficeAsync(int officeId);
        Task<bool> ExistsForBranchAsync(int branchId);
        Task<bool> ExistsForSiteAsync(int siteId);
        /// <summary>هل يتابع القسم (بصفة التنسيق والارتباط) دراسة فرع جغرافي جارية: تكليف غير ملغى، طلب غير ملغى، ومشروعه غير موجود أو غير منتهٍ</summary>
        Task<bool> FollowsLiveRegionalStudyAsync(int departmentId);
    }
}

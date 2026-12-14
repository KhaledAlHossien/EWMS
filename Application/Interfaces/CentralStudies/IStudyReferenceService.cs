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
    }
}

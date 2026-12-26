namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>
    /// حراسة الحذف: هل يرتبط مستخدم أو فرع أو موقع أو مشروع دراسات بسجلات الإشراف (العلاقات Restrict).
    /// الجهات المستفيدة يحرسها IStudyLookupService (InUse) لأنها قائمة مشتركة مع الدراسات.
    /// </summary>
    public interface ISupervisionReferenceService
    {
        Task<bool> ExistsForUserAsync(int userId);
        Task<bool> ExistsForBranchAsync(int branchId);
        Task<bool> ExistsForSiteAsync(int siteId);
        Task<bool> ExistsForStudyProjectAsync(int studyProjectId);
    }
}

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>متابعة التنفيذ من الوثائق، لصفحة كاملة من العقود أو المشاريع معاً</summary>
    public interface ISupervisionFollowUpService
    {
        Task<List<SupervisionContractFollowUpRow>> GetForContractsAsync(IReadOnlyCollection<int> contractIds, DateTime now);
        /// <summary>كل عقود هذه المشاريع</summary>
        Task<List<SupervisionContractFollowUpRow>> GetForProjectsAsync(IReadOnlyCollection<int> projectIds, DateTime now);
    }
}

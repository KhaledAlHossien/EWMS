using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.FollowUp
{
    /// <summary>يضيف متابعة التنفيذ إلى صفحة من العقود أو المشاريع، أو إلى سجل واحد</summary>
    public class SupervisionFollowUpSupport
    {
        private readonly ISupervisionFollowUpService _service;

        public SupervisionFollowUpSupport(ISupervisionFollowUpService service) => _service = service;

        public async Task AddAsync(IReadOnlyCollection<SupervisionContractDto> contracts, Viewer viewer, DateTime now)
        {
            if (contracts.Count == 0) return;
            var rows = (await _service.GetForContractsAsync(contracts.Select(c => c.Id).ToList(), now)).ToDictionary(r => r.ContractId);
            foreach (var contract in contracts)
                if (rows.TryGetValue(contract.Id, out var row)) contract.FollowUp = SupervisionFollowUpRules.Contract(row, viewer, now.Date);
        }

        public async Task AddAsync(IReadOnlyCollection<SupervisionProjectDto> projects, Viewer viewer, DateTime now)
        {
            if (projects.Count == 0) return;
            var rows = (await _service.GetForProjectsAsync(projects.Select(p => p.Id).ToList(), now)).ToLookup(r => r.ProjectId);
            foreach (var project in projects) project.FollowUp = SupervisionFollowUpRules.Project(rows[project.Id], viewer, now.Date);
        }
    }
}

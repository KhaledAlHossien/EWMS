using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Queries.GetCommittees
{
    /// <summary>
    /// قرارات لجنة جلسة المرحلة الحالية للعملية (الفنية أو المالية) في فرعها، والافتراضي منها ما يسري اليوم. فارغة لعملية ليست في
    /// مرحلة فض.
    /// </summary>
    public class GetSupervisionTenderSessionCommitteesQueryHandler : IRequestHandler<GetSupervisionTenderSessionCommitteesQuery, List<SupervisionDocumentPickDto>>
    {
        private readonly ISupervisionTenderSessionService _service;
        private readonly ISupervisionDocumentService _documents;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionKit _kit;

        public GetSupervisionTenderSessionCommitteesQueryHandler(ISupervisionTenderSessionService service, ISupervisionDocumentService documents,
            SupervisionTenderSupport tenders, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _tenders = tenders;
            _kit = kit;
        }

        public async Task<List<SupervisionDocumentPickDto>> Handle(GetSupervisionTenderSessionCommitteesQuery request, CancellationToken ct)
        {
            var tender = await _tenders.LoadAsync(request.TenderId, await _kit.ViewerAsync());
            if (SupervisionTenderRules.PhaseOf(tender.Status) is not { } phase) return [];
            var (committee, branchId) = (SupervisionTenderDocumentRules.CommitteeOf(phase), tender.Project.BranchId);
            var items = await _documents.GetCommitteesAsync(committee, branchId, contractId: null);
            var current = await _service.FindCommitteeAsync(branchId, committee, DateTime.Now);
            foreach (var item in items) item.IsDefault = item.Id == current;
            return items;
        }
    }
}

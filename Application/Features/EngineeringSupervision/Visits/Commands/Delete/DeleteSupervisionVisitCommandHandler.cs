using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Findings;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Delete
{
    /// <summary>
    /// زيارة سُجّلت خطأً: مسودة بلا مرفقات. ملاحظاتها تُحذف معها ما لم تتابعها زيارة أخرى، وما تابعته من ملاحظات سابقة يُرفع
    /// ويعود حالها كما كان.
    /// </summary>
    public class DeleteSupervisionVisitCommandHandler : IRequestHandler<DeleteSupervisionVisitCommand, Unit>
    {
        private readonly ISupervisionVisitService _visits;
        private readonly ISupervisionFindingService _findings;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _support;
        private readonly SupervisionVisitNotices _notices;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionVisitCommandHandler(ISupervisionVisitService visits, ISupervisionFindingService findings, SupervisionDocumentSupport documents,
            SupervisionVisitSupport support, SupervisionVisitNotices notices, SupervisionKit kit)
        {
            _visits = visits;
            _findings = findings;
            _documents = documents;
            _support = support;
            _notices = notices;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionVisitCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadDraftAsync(request.Id, viewer, SupervisionDocumentKind.FieldVisit);
            await _documents.EnsureNoAttachmentsAsync(document);
            var now = DateTime.Now;
            var findings = await _findings.GetForContractAsync(document.ContractId!.Value);
            var opened = findings.Where(f => f.OpenedInDocumentId == document.Id).ToList();
            opened.ForEach(SupervisionVisitResultsWriter.EnsureNotFollowed);
            await _support.EnsureNotCheckedElsewhereAsync(opened, document.Id);
            foreach (var finding in findings.Except(opened))
                if (finding.FollowUps.RemoveAll(f => f.DocumentId == document.Id) > 0) SupervisionFindingRules.Refresh(finding, now);
            await _visits.LoadChecksAsync(document.Visit!);

            var (staff, planned) = (SupervisionVisitNotices.StaffOf(document), document.Visit!.EnteredAt == null);
            await _visits.DeleteAsync(document, opened);
            await _documents.LogAsync(document, SupervisionLogAction.Deleted, "حذف",
                opened.Count > 0 ? $"وملاحظاتها: {string.Join("، ", opened.Select(f => f.RefNumber).Order())}" : null);
            if (planned) await _notices.DismissedAsync(document, staff, viewer, now, "حُذفت الزيارة");
            return Unit.Value;
        }
    }
}

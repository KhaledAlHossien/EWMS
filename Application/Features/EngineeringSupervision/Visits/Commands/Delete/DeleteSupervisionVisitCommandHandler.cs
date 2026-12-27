using Application.Features.EngineeringSupervision.Documents;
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
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _support;
        private readonly SupervisionVisitNotices _notices;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionVisitCommandHandler(SupervisionDocumentSupport documents, SupervisionVisitSupport support, SupervisionVisitNotices notices, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _notices = notices;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionVisitCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.FieldVisit);
            await _documents.EnsureNoAttachmentsAsync(document);
            var now = DateTime.Now;
            var (staff, planned) = (SupervisionVisitNotices.StaffOf(document), document.Visit!.EnteredAt == null);
            var details = await _support.DeleteAsync(document, now);
            await _documents.LogAsync(document, SupervisionLogAction.Deleted, "حذف", details);
            if (planned) await _notices.DismissedAsync(document, staff, viewer, now, "حُذفت الزيارة");
            return Unit.Value;
        }
    }
}

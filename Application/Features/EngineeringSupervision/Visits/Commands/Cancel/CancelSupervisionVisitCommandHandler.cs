using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.Cancel
{
    /// <summary>زيارة مخططة لم تتم: تُلغى بسبب ويبقى رقمها في السجل (والعودة عن الإلغاء من SupervisionDocuments/ReturnToDraft)</summary>
    public class CancelSupervisionVisitCommandHandler : IRequestHandler<CancelSupervisionVisitCommand, SupervisionVisitDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _support;
        private readonly SupervisionVisitNotices _notices;
        private readonly SupervisionKit _kit;

        public CancelSupervisionVisitCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionVisitSupport support,
            SupervisionVisitNotices notices, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _notices = notices;
            _kit = kit;
        }

        public async Task<SupervisionVisitDto> Handle(CancelSupervisionVisitCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.FieldVisit);
            if (document.Visit!.EnteredAt != null) throw new InvalidOperationException("أُدخلت نتائج الزيارة — لا تُلغى زيارة تمت");
            var now = DateTime.Now;
            document.Status = SupervisionDocumentStatus.Cancelled;
            document.StatusReason = request.Dto.Reason.Trim();
            document.UpdatedAt = now;
            await _service.UpdateAsync(document, request.Dto.RowVersion);
            await _documents.LogAsync(document, SupervisionLogAction.Cancelled, "ألغى", $"السبب: {document.StatusReason}");
            await _notices.DismissedAsync(document, SupervisionVisitNotices.StaffOf(document), viewer, now, $"أُلغيت الزيارة: {document.StatusReason}");
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Visits;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Commands.Delete
{
    /// <summary>مسودة (أو مرفوض) بلا مرفقات؛ وملاحظاته تُحذف معه كما في الزيارات ما لم تتابعها زيارة</summary>
    public class DeleteSupervisionQualityReportCommandHandler : IRequestHandler<DeleteSupervisionQualityReportCommand, Unit>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _visits;
        private readonly SupervisionKit _kit;

        public DeleteSupervisionQualityReportCommandHandler(SupervisionDocumentSupport documents, SupervisionVisitSupport visits, SupervisionKit kit)
        {
            _documents = documents;
            _visits = visits;
            _kit = kit;
        }

        public async Task<Unit> Handle(DeleteSupervisionQualityReportCommand request, CancellationToken ct)
        {
            var document = await _documents.LoadEditableAsync(request.Id, await _kit.ViewerAsync(), SupervisionDocumentKind.QualityReport);
            await _documents.EnsureNoAttachmentsAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Deleted, "حذف", await _visits.DeleteAsync(document, DateTime.Now));
            return Unit.Value;
        }
    }
}

using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Commands.Create
{
    /// <summary>
    /// مسودة محضر حصر لعقد موقّع، أو تقرير الحصر الفعلي لعقد انتهت أعماله. بنوده تُكتب هنا أو تُستورد من Excel، والمحضر المرحلي قد
    /// يبقى بنسبته المكتوبة بلا بنود.
    /// </summary>
    public class CreateSupervisionQuantityReportCommandHandler : IRequestHandler<CreateSupervisionQuantityReportCommand, SupervisionQuantityReportDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionQuantitySupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionQuantityReportCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents,
            SupervisionQuantitySupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionQuantityReportDto> Handle(CreateSupervisionQuantityReportCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var kind = (SupervisionDocumentKind)(request.Dto.Kind ?? (int)SupervisionDocumentKind.QuantityReport);
            var contract = await _documents.ContractForAsync(kind, request.Dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(kind, contract.Project, contract, viewer);
            document.QuantityReport = new SupervisionQuantityReport();
            await _support.ApplyAsync(request.Dto, document);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف",
                $"الفترة: {document.QuantityReport.PeriodFrom:yyyy/MM/dd} – {document.QuantityReport.PeriodTo:yyyy/MM/dd}\nالبنود: {document.QuantityReport.Lines.Count}");
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

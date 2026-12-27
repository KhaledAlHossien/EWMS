using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Commands.Create
{
    /// <summary>مسودة تقرير دوري لعقد موقّع، أو مطابقة الاستلام لعقد انتهت أعماله</summary>
    public class CreateSupervisionMaterialReportCommandHandler : IRequestHandler<CreateSupervisionMaterialReportCommand, SupervisionMaterialReportDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionMaterialSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionMaterialReportCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents,
            SupervisionMaterialSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionMaterialReportDto> Handle(CreateSupervisionMaterialReportCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var kind = (SupervisionDocumentKind)(request.Dto.Kind ?? (int)SupervisionDocumentKind.MaterialReport);
            var contract = await _documents.ContractForAsync(kind, request.Dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(kind, contract.Project, contract, viewer);
            document.MaterialReport = new SupervisionMaterialReport();
            await _support.ApplyAsync(request.Dto, document, viewer);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف", $"المواد: {document.MaterialReport.Lines.Count}");
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

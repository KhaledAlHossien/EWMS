using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Commands.Create
{
    public class CreateSupervisionWarningCommandHandler : IRequestHandler<CreateSupervisionWarningCommand, SupervisionWarningDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionWarningSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionWarningCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionWarningSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionWarningDto> Handle(CreateSupervisionWarningCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.ContractorWarning, request.Dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.ContractorWarning, contract.Project, contract, viewer);
            document.Warning = new SupervisionWarning();
            SupervisionWarningSupport.Apply(request.Dto, document);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف",
                $"المخالفة: {SupervisionRules.Name(document.Warning.Reason)}\nالمهلة حتى: {document.Warning.Deadline:yyyy/MM/dd}");
            return await _support.DetailAsync(document, viewer);
        }
    }
}

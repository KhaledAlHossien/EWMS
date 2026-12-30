using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Commands.Create
{
    public class CreateSupervisionContractChangeCommandHandler : IRequestHandler<CreateSupervisionContractChangeCommand, SupervisionContractChangeDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionChangeSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionContractChangeCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionChangeSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractChangeDto> Handle(CreateSupervisionContractChangeCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.ChangeOrder, request.Dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.ChangeOrder, contract.Project, contract, viewer);
            document.Change = new SupervisionContractChange();
            await _support.ApplyAsync(request.Dto, document);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            var dto = await _support.DetailAsync(document, viewer);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف", $"جهة الطلب: {dto.RequestedByName}\n{SupervisionChangeLog.Effect(dto)}");
            return dto;
        }
    }
}

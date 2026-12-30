using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Create
{
    /// <summary>ملحق عقد عن أمر تغيير معتمد؛ ملحق واحد لكل أمر</summary>
    public class CreateSupervisionContractAnnexCommandHandler : IRequestHandler<CreateSupervisionContractAnnexCommand, SupervisionContractAnnexDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionAnnexSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionContractAnnexCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionAnnexSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractAnnexDto> Handle(CreateSupervisionContractAnnexCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var order = await _support.OrderForAsync(request.Dto.ChangeId, viewer);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.ContractAnnex, order.Project!, order.Contract, viewer);
            document.ChangeDocumentId = order.Id;
            SupervisionDocumentSupport.ApplyHeader(document, request.Dto);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            var dto = await _support.DetailAsync(document, viewer);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف", $"أمر التغيير: {order.Number}\n{SupervisionChangeLog.Effect(dto.Change)}");
            return dto;
        }
    }
}

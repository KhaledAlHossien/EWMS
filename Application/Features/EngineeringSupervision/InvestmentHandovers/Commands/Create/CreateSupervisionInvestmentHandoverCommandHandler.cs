using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Create
{
    /// <summary>مسودة محضر تسليم؛ لعقد بدأت أعماله، وقد يكون له أكثر من محضر (تسليم على مراحل)</summary>
    public class CreateSupervisionInvestmentHandoverCommandHandler : IRequestHandler<CreateSupervisionInvestmentHandoverCommand, SupervisionInvestmentHandoverDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionInvestmentHandoverSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionInvestmentHandoverCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents,
            SupervisionInvestmentHandoverSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionInvestmentHandoverDto> Handle(CreateSupervisionInvestmentHandoverCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.InvestmentHandover, request.Dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.InvestmentHandover, contract.Project, contract, viewer);
            document.InvestmentHandover = new SupervisionInvestmentHandover();
            SupervisionInvestmentHandoverSupport.Apply(request.Dto, document);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف");
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

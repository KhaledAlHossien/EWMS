using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Commands.Create
{
    /// <summary>مسودة مطابقة بكل بند نُفّذ منه شيء، تنتظر كميات الكشوف (في النموذج، أو بعدها من Excel)</summary>
    public class CreateSupervisionPriceMatchCommandHandler : IRequestHandler<CreateSupervisionPriceMatchCommand, SupervisionPriceMatchDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionPriceMatchSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionPriceMatchCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionPriceMatchSupport support,
            SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionPriceMatchDto> Handle(CreateSupervisionPriceMatchCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.PriceMatch, request.Dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.PriceMatch, contract.Project, contract, viewer);
            document.PriceMatch = new SupervisionPriceMatch();
            await _support.ApplyAsync(request.Dto, document);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف", $"البنود: {document.PriceMatch.Lines.Count}");
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

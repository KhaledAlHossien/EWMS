using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Commands.Create
{
    /// <summary>مسودة محضر استلام مؤقت أو نهائي على قرار لجنته</summary>
    public class CreateSupervisionAcceptanceCommandHandler : IRequestHandler<CreateSupervisionAcceptanceCommand, SupervisionAcceptanceDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionAcceptanceSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionAcceptanceCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionAcceptanceSupport support,
            SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionAcceptanceDto> Handle(CreateSupervisionAcceptanceCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var kind = (SupervisionDocumentKind)request.Dto.Kind;
            var contract = await _documents.ContractForAsync(kind, request.Dto.ContractId, viewer);
            await _support.EnsureOnlyAsync(contract.Id, kind);
            var document = SupervisionDocumentSupport.New(kind, contract.Project, contract, viewer);
            document.Acceptance = new SupervisionAcceptance();
            await _support.ApplyAsync(request.Dto, document);
            contract.UpdatedAt = document.CreatedAt;   // رمز تزامن العقد: محضران جديدان في اللحظة نفسها لا يمران معاً
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف", $"يوم الكشف: {document.Acceptance.InspectionDate:yyyy/MM/dd}\nالنتيجة: {SupervisionRules.Name(document.Acceptance.Result)}");
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

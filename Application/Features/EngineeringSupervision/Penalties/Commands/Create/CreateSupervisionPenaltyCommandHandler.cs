using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Commands.Create
{
    /// <summary>كتاب غرامة لعقد انتهت أعماله متأخرة أو مفسوخ؛ كتاب واحد لكل عقد</summary>
    public class CreateSupervisionPenaltyCommandHandler : IRequestHandler<CreateSupervisionPenaltyCommand, SupervisionPenaltyDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionPenaltySupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionPenaltyCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionPenaltySupport support,
            SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionPenaltyDto> Handle(CreateSupervisionPenaltyCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.PenaltyLetter, request.Dto.ContractId, viewer);
            await _support.EnsureOnlyAsync(contract.Id);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.PenaltyLetter, contract.Project, contract, viewer);
            document.Penalty = new SupervisionPenalty();
            SupervisionPenaltySupport.Apply(request.Dto, document);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف",
                $"الغرامة: {SupervisionChanges.Number(document.Penalty.Amount)} {SupervisionRules.Name(contract.Currency)} ({SupervisionChanges.Number(document.Penalty.AppliedPercent)}%)");
            return await _support.DetailAsync(document, viewer);
        }
    }
}

using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Commands.Create
{
    /// <summary>مسودة بطاقة تقييم؛ تُستكمل علاماتها قبل إرسالها للتوقيع</summary>
    public class CreateSupervisionEvaluationCommandHandler : IRequestHandler<CreateSupervisionEvaluationCommand, SupervisionEvaluationDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionEvaluationSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionEvaluationCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport documents, SupervisionEvaluationSupport support,
            SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionEvaluationDto> Handle(CreateSupervisionEvaluationCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.ContractorEvaluation, request.Dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.ContractorEvaluation, contract.Project, contract, viewer);
            document.Evaluation = new SupervisionEvaluation();
            await _support.ApplyAsync(request.Dto, document);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف", $"المقاول: {contract.Contractor.Name}");
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Evaluations.Queries.GetById
{
    public class GetSupervisionEvaluationByIdQueryHandler : IRequestHandler<GetSupervisionEvaluationByIdQuery, SupervisionEvaluationDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionEvaluationSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionEvaluationByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionEvaluationSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionEvaluationDto> Handle(GetSupervisionEvaluationByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.ContractorEvaluation);
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using MediatR;

namespace Application.Features.EngineeringSupervision.Acceptances.Queries.GetById
{
    public class GetSupervisionAcceptanceByIdQueryHandler : IRequestHandler<GetSupervisionAcceptanceByIdQuery, SupervisionAcceptanceDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionAcceptanceSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionAcceptanceByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionAcceptanceSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionAcceptanceDto> Handle(GetSupervisionAcceptanceByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionAcceptanceRules.Kinds);
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

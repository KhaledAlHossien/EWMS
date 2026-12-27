using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Queries.GetById
{
    public class GetSupervisionVisitByIdQueryHandler : IRequestHandler<GetSupervisionVisitByIdQuery, SupervisionVisitDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionVisitByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionVisitSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionVisitDto> Handle(GetSupervisionVisitByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.FieldVisit);
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderSessions.Queries.GetById
{
    public class GetSupervisionTenderSessionByIdQueryHandler : IRequestHandler<GetSupervisionTenderSessionByIdQuery, SupervisionTenderSessionDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionTenderSessionSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionTenderSessionByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionTenderSessionSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderSessionDto> Handle(GetSupervisionTenderSessionByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.TenderSession);
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

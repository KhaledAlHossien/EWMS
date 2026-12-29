using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.TenderAwards.Queries.GetById
{
    public class GetSupervisionTenderAwardByIdQueryHandler : IRequestHandler<GetSupervisionTenderAwardByIdQuery, SupervisionTenderAwardDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionTenderAwardSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionTenderAwardByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionTenderAwardSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderAwardDto> Handle(GetSupervisionTenderAwardByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            return await _support.DetailAsync(await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.TenderAward), viewer);
        }
    }
}

using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Penalties.Queries.GetById
{
    public class GetSupervisionPenaltyByIdQueryHandler : IRequestHandler<GetSupervisionPenaltyByIdQuery, SupervisionPenaltyDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionPenaltySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionPenaltyByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionPenaltySupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionPenaltyDto> Handle(GetSupervisionPenaltyByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            return await _support.DetailAsync(await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.PenaltyLetter), viewer);
        }
    }
}

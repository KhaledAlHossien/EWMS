using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.PriceMatches.Queries.GetById
{
    public class GetSupervisionPriceMatchByIdQueryHandler : IRequestHandler<GetSupervisionPriceMatchByIdQuery, SupervisionPriceMatchDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionPriceMatchSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionPriceMatchByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionPriceMatchSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionPriceMatchDto> Handle(GetSupervisionPriceMatchByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.PriceMatch);
            return await _support.DetailAsync(document.Id, viewer, request.AllItems);
        }
    }
}

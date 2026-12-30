using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Annexes.Queries.GetById
{
    public class GetSupervisionContractAnnexByIdQueryHandler : IRequestHandler<GetSupervisionContractAnnexByIdQuery, SupervisionContractAnnexDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionAnnexSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractAnnexByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionAnnexSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractAnnexDto> Handle(GetSupervisionContractAnnexByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            return await _support.DetailAsync(await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.ContractAnnex), viewer);
        }
    }
}

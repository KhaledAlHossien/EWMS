using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Queries.GetById
{
    public class GetSupervisionContractChangeByIdQueryHandler : IRequestHandler<GetSupervisionContractChangeByIdQuery, SupervisionContractChangeDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionChangeSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractChangeByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionChangeSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractChangeDto> Handle(GetSupervisionContractChangeByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            return await _support.DetailAsync(await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.ChangeOrder), viewer);
        }
    }
}

using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Warnings.Queries.GetById
{
    public class GetSupervisionWarningByIdQueryHandler : IRequestHandler<GetSupervisionWarningByIdQuery, SupervisionWarningDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionWarningSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionWarningByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionWarningSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionWarningDto> Handle(GetSupervisionWarningByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            return await _support.DetailAsync(await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.ContractorWarning), viewer);
        }
    }
}

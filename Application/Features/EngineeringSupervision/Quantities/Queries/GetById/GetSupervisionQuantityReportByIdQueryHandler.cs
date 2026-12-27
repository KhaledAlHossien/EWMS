using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Quantities.Queries.GetById
{
    public class GetSupervisionQuantityReportByIdQueryHandler : IRequestHandler<GetSupervisionQuantityReportByIdQuery, SupervisionQuantityReportDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionQuantitySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionQuantityReportByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionQuantitySupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionQuantityReportDto> Handle(GetSupervisionQuantityReportByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.QuantityReport);
            return await _support.DetailAsync(document.Id, viewer, request.AllItems);
        }
    }
}

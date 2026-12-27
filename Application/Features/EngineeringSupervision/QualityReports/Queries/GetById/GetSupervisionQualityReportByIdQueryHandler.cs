using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Queries.GetById
{
    public class GetSupervisionQualityReportByIdQueryHandler : IRequestHandler<GetSupervisionQualityReportByIdQuery, SupervisionQualityReportDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionQualityReportSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionQualityReportByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionQualityReportSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionQualityReportDto> Handle(GetSupervisionQualityReportByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.QualityReport);
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

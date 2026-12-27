using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Materials.Queries.GetById
{
    public class GetSupervisionMaterialReportByIdQueryHandler : IRequestHandler<GetSupervisionMaterialReportByIdQuery, SupervisionMaterialReportDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionMaterialSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionMaterialReportByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionMaterialSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionMaterialReportDto> Handle(GetSupervisionMaterialReportByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.MaterialReport);
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

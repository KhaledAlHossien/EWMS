using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.InvestmentHandovers.Queries.GetById
{
    public class GetSupervisionInvestmentHandoverByIdQueryHandler : IRequestHandler<GetSupervisionInvestmentHandoverByIdQuery, SupervisionInvestmentHandoverDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionInvestmentHandoverSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionInvestmentHandoverByIdQueryHandler(SupervisionDocumentSupport documents, SupervisionInvestmentHandoverSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionInvestmentHandoverDto> Handle(GetSupervisionInvestmentHandoverByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _documents.LoadAsync(request.Id, viewer, SupervisionDocumentKind.InvestmentHandover);
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

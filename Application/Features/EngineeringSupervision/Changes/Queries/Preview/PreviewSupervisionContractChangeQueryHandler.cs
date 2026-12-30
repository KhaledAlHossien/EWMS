using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Changes.Queries.Preview
{
    public class PreviewSupervisionContractChangeQueryHandler : IRequestHandler<PreviewSupervisionContractChangeQuery, SupervisionChangePreviewDto>
    {
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionChangeSupport _support;
        private readonly SupervisionKit _kit;

        public PreviewSupervisionContractChangeQueryHandler(SupervisionDocumentSupport documents, SupervisionChangeSupport support, SupervisionKit kit)
        {
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionChangePreviewDto> Handle(PreviewSupervisionContractChangeQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.ChangeOrder, request.Dto.ContractId, viewer);
            // أمر مؤقت خارج المتابعة: لا يُحفظ منه شيء
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.ChangeOrder, contract.Project, contract, viewer);
            document.Change = new SupervisionContractChange();
            await _support.ApplyEffectAsync(request.Dto, document);
            return await _support.PreviewAsync(document, viewer);
        }
    }
}

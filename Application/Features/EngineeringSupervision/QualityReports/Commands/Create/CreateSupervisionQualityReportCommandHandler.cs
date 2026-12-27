using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Visits;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Commands.Create
{
    /// <summary>مسودة تقرير لجنة الجودة لعقد انتهت أعماله، بلجنته وفحوصه وملاحظاته في حفظ واحد. حالة ملاحظات العقد تتغير فوراً كما في الزيارات</summary>
    public class CreateSupervisionQualityReportCommandHandler : IRequestHandler<CreateSupervisionQualityReportCommand, SupervisionQualityReportDto>
    {
        private readonly ISupervisionVisitService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _visits;
        private readonly SupervisionQualityReportSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionQualityReportCommandHandler(ISupervisionVisitService service, SupervisionDocumentSupport documents, SupervisionVisitSupport visits,
            SupervisionQualityReportSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _visits = visits;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionQualityReportDto> Handle(CreateSupervisionQualityReportCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var contract = await _documents.ContractForAsync(SupervisionDocumentKind.QualityReport, dto.ContractId, viewer);
            var document = SupervisionDocumentSupport.New(SupervisionDocumentKind.QualityReport, contract.Project, contract, viewer);
            document.Visit = new SupervisionVisit { VisitType = SupervisionVisitType.Quality, EnteredAt = document.CreatedAt, EnteredByUserId = viewer.Id };
            await _support.ApplyAsync(dto, document);
            var writer = await _visits.WriteListsAsync(document, dto.Findings, dto.FollowUps, dto.Checks, document.CreatedAt);
            await _documents.NumberAsync(document);
            await _service.AddAsync(document, writer.Added);
            await _documents.LogAsync(document, SupervisionLogAction.Created, "أضاف", writer.Summary());
            return await _support.DetailAsync(document.Id, viewer);
        }
    }
}

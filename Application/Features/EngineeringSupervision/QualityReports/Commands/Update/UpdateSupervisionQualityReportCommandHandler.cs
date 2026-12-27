using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Visits;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.QualityReports.Commands.Update
{
    /// <summary>مسودة (أو مرفوض يعود مسودة)؛ وعقده لا يتغير</summary>
    public class UpdateSupervisionQualityReportCommandHandler : IRequestHandler<UpdateSupervisionQualityReportCommand, SupervisionQualityReportDto>
    {
        private readonly ISupervisionVisitService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _visits;
        private readonly SupervisionQualityReportSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionQualityReportCommandHandler(ISupervisionVisitService service, SupervisionDocumentSupport documents, SupervisionVisitSupport visits,
            SupervisionQualityReportSupport support, SupervisionKit kit)
        {
            _service = service;
            _documents = documents;
            _visits = visits;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionQualityReportDto> Handle(UpdateSupervisionQualityReportCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var document = await _documents.LoadEditableAsync(request.Id, viewer, SupervisionDocumentKind.QualityReport);
            var before = await _support.DetailAsync(document.Id, viewer);
            var now = DateTime.Now;
            await _support.ApplyAsync(dto, document);
            var writer = await _visits.WriteListsAsync(document, dto.Findings, dto.FollowUps, dto.Checks, now);
            document.UpdatedAt = now;
            await _service.SaveAsync(document, writer.Added, writer.Removed, dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            await _documents.LogAsync(document, SupervisionLogAction.Edited, "عدّل",
                string.Join("\n", new[] { SupervisionQualityReportChanges.Between(before, after).Text, writer.Summary() }.Where(x => !string.IsNullOrEmpty(x))));
            return after;
        }
    }
}

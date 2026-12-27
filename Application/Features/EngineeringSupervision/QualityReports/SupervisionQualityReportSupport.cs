using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Visits;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.QualityReports
{
    /// <summary>
    /// ما تتشاركه عمليات تقارير لجنة الجودة. التقرير كشف ميداني كالزيارة: يفتح ملاحظات على العقد ويغلق ما عولج منها، فلا تضيع
    /// ملاحظة بين زيارات الإشراف ولجنة الجودة.
    /// </summary>
    public class SupervisionQualityReportSupport
    {
        private readonly ISupervisionVisitService _service;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _visits;

        public SupervisionQualityReportSupport(ISupervisionVisitService service, SupervisionDocumentSupport documents, SupervisionVisitSupport visits)
        {
            _service = service;
            _documents = documents;
            _visits = visits;
        }

        /// <summary>الرأس واللجنة وكشفها؛ والقوائم بـ SupervisionVisitSupport.WriteListsAsync</summary>
        public async Task ApplyAsync(SupervisionQualityReportFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            await _documents.SetMembersAsync(document, dto.Members);
            var visit = document.Visit!;
            visit.PlannedAt = SupervisionRules.Local(dto.VisitedAt);
            visit.VisitedAt = visit.PlannedAt;
            visit.CheckedReferences = SupervisionQualityReportRules.Combine(dto.CheckedReferences);
            visit.Recommendations = SupervisionRules.Clean(dto.Recommendations);
        }

        // ════════════════════ الـ DTO ════════════════════

        public async Task<List<SupervisionQualityReportDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer) =>
            SupervisionDocumentSupport.Join(headers, await _service.GetQualityDtosAsync(headers.Select(h => h.Id).ToList()), viewer);

        public async Task<SupervisionQualityReportDto> DetailAsync(int id, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _service.GetQualityDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.QualityReport);
            dto.Document = header;
            (dto.Checks, dto.Findings, dto.FollowUps, dto.PendingFindings) = await _visits.ListsAsync(header, dto.VisitedAt, DateTime.Now);

            if (header.Contract!.ActualEndDate is DateTime ended && dto.VisitedAt.Date < ended)
                header.Warnings.Add($"زيارة اللجنة قبل انتهاء أعمال العقد ({ended:yyyy/MM/dd})");
            if (header.DocumentDate < dto.VisitedAt.Date) header.Warnings.Add($"تاريخ التقرير قبل زيارة اللجنة ({dto.VisitedAt:yyyy/MM/dd})");
            SupervisionVisitSupport.AddListWarnings(header.Warnings, dto.Checks, dto.PendingFindings, "هذا التقرير");
            return dto;
        }
    }
}

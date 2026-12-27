using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Visits.Commands.SaveResults
{
    /// <summary>
    /// نتائج الزيارة بعد العودة: وقتها الفعلي وما كُتب على ورقتها، وفحوصها، والملاحظات التي فتحتها، وما تابعته من ملاحظات سابقة —
    /// في حفظ واحد. تُعدَّل حتى الأرشفة، وتُحسب حالة ملاحظات العقد فوراً دون انتظارها.
    /// </summary>
    public class SaveSupervisionVisitResultsCommandHandler : IRequestHandler<SaveSupervisionVisitResultsCommand, SupervisionVisitDto>
    {
        private readonly ISupervisionVisitService _visits;
        private readonly ISupervisionFindingService _findings;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionVisitSupport _support;
        private readonly SupervisionKit _kit;

        public SaveSupervisionVisitResultsCommandHandler(ISupervisionVisitService visits, ISupervisionFindingService findings, ISupervisionContractService contracts,
            SupervisionDocumentSupport documents, SupervisionVisitSupport support, SupervisionKit kit)
        {
            _visits = visits;
            _findings = findings;
            _contracts = contracts;
            _documents = documents;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionVisitDto> Handle(SaveSupervisionVisitResultsCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var document = await _documents.LoadDraftAsync(request.Id, viewer, SupervisionDocumentKind.FieldVisit);
            if (!SupervisionVisitSupport.MayEnterResults(SupervisionDocumentSupport.IsMine(document, viewer), viewer))
                throw new UnauthorizedAccessException("نتائج الزيارة يُدخلها من خرج إليها أو من يملك تعديل الزيارات");
            var before = await _support.DetailAsync(document.Id, viewer);
            var now = DateTime.Now;

            await ApplyFieldsAsync(dto, document, viewer, now);
            var writer = await WriteListsAsync(dto, document, now);
            await _visits.SaveAsync(document, writer.Added, writer.Removed, dto.RowVersion);

            var after = await _support.DetailAsync(document.Id, viewer);
            var details = string.Join("\n", new[] { SupervisionVisitChanges.Between(before, after).Text, writer.Summary() }.Where(x => !string.IsNullOrEmpty(x)));
            await _documents.LogAsync(document, SupervisionLogAction.Edited, before.EnteredAt == null ? "أدخل نتائج" : "عدّل نتائج", details);
            return after;
        }

        private async Task ApplyFieldsAsync(SupervisionVisitResultsDto dto, SupervisionDocument document, Viewer viewer, DateTime now)
        {
            await _support.SetStaffAsync(document, dto.People);
            if (!SupervisionVisitSupport.MayEnterResults(SupervisionDocumentSupport.IsMine(document, viewer), viewer))
                throw new InvalidOperationException("اسمك على الزيارة هو ما يتيح لك إدخال نتائجها — إن لم تخرج إليها فليُدخلها من خرج أو من يعدّل الزيارات");

            var visit = document.Visit!;
            var nextVisit = dto.NextVisitDate?.Date;
            if (visit.NextVisitDate != nextVisit) visit.NextVisitReminderAt = null;
            visit.VisitedAt = SupervisionRules.Local(dto.VisitedAt);
            visit.ContractorRepresentative = SupervisionRules.Clean(dto.ContractorRepresentative);
            visit.SiteEngineer = SupervisionRules.Clean(dto.SiteEngineer);
            visit.WorksInProgress = SupervisionRules.Clean(dto.WorksInProgress);
            visit.WorkProgressPercent = dto.WorkProgressPercent;
            visit.Recommendations = SupervisionRules.Clean(dto.Recommendations);
            visit.ReferredTo = SupervisionRules.Clean(dto.ReferredTo);
            visit.NextVisitDate = nextVisit;
            if (visit.EnteredAt == null) (visit.EnteredAt, visit.EnteredByUserId) = (now, viewer.Id);
            document.DocumentDate = visit.VisitedAt.Value.Date;
            document.UpdatedAt = now;
        }

        private async Task<SupervisionVisitResultsWriter> WriteListsAsync(SupervisionVisitResultsDto dto, SupervisionDocument document, DateTime now)
        {
            var contractId = document.ContractId!.Value;
            await _visits.LoadChecksAsync(document.Visit!);
            var usesItems = dto.Findings?.Any(f => f.ContractItemId is > 0) == true || dto.Checks?.Any(c => c.ContractItemId is > 0) == true;
            HashSet<int> itemIds = usesItems ? (await _contracts.GetItemsAsync(contractId)).Select(i => i.Id).ToHashSet() : [];
            var writer = new SupervisionVisitResultsWriter(document, await _findings.GetForContractAsync(contractId), itemIds, now);
            var saved = dto.Findings == null ? null : writer.SaveFindings(dto.Findings);
            if (dto.FollowUps != null) writer.SaveFollowUps(dto.FollowUps);
            if (dto.Checks != null) writer.SaveChecks(dto.Checks, saved);
            writer.EnsureOrder();
            writer.Refresh();
            await _support.EnsureNotCheckedElsewhereAsync(writer.Removed, document.Id);
            return writer;
        }
    }
}

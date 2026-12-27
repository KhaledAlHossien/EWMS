using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Acceptances
{
    /// <summary>ما تتشاركه عمليات محضري الاستلام: لجنته وتواريخه وضمانه، والـ DTO بتنبيهاته</summary>
    public class SupervisionAcceptanceSupport
    {
        private readonly ISupervisionAcceptanceService _service;
        private readonly ISupervisionDocumentService _headers;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionAcceptanceSupport(ISupervisionAcceptanceService service, ISupervisionDocumentService headers, SupervisionDocumentSupport documents)
        {
            _service = service;
            _headers = headers;
            _documents = documents;
        }

        /// <summary>محضر واحد قيد الإعداد لكل عقد؛ ومحضر أُرشف «مرفوضاً» لا يمنع ما بعده</summary>
        public async Task EnsureOnlyAsync(int contractId, SupervisionDocumentKind kind)
        {
            if (await _headers.GetOtherAsync(contractId, kind, exceptId: 0) is { } other && other.Status != SupervisionDocumentStatus.Archived)
                throw new InvalidOperationException($"للعقد {SupervisionRules.Name(kind)} لم يُؤرشف: {other.Number} ({SupervisionRules.Name(other.Status)}) — أكمله أو احذفه بدل إضافة غيره");
        }

        // ════════════════════ التطبيق ════════════════════

        public async Task ApplyAsync(SupervisionAcceptanceFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var (acceptance, contract) = (document.Acceptance!, document.Contract!);
            var final = document.Kind == SupervisionDocumentKind.FinalAcceptance;
            var inspection = dto.InspectionDate.Date;
            if (SupervisionAcceptanceRules.InspectionProblem(document.Kind, inspection,
                    final ? await _service.GetProvisionalDateAsync(contract.Id) : contract.ActualEndDate) is string problem)
                throw new InvalidOperationException(problem);

            acceptance.CommitteeDocumentId = await CommitteeAsync(document, dto.CommitteeDocumentId);
            acceptance.InspectionDate = inspection;
            acceptance.Result = (SupervisionAcceptanceResult)dto.Result;
            acceptance.CommitteeNotes = SupervisionRules.Clean(dto.CommitteeNotes);
            // الضمان يبدأ بالاستلام المؤقت المقبول وحده؛ والمقاول ومندوب المالك يوقّعان المؤقت، والمطالبة تسبق النهائي
            var accepted = !final && acceptance.Result != SupervisionAcceptanceResult.Rejected;
            (acceptance.WarrantyStart, acceptance.WarrantyEnd) = accepted
                ? SupervisionAcceptanceRules.Warranty(inspection, dto.WarrantyStart, dto.WarrantyEnd, contract.WarrantyMonths) : ((DateTime?)null, (DateTime?)null);
            acceptance.ContractorSignerName = final ? null : SupervisionRules.Clean(dto.ContractorSignerName);
            acceptance.OwnerDelegateName = final ? null : SupervisionRules.Clean(dto.OwnerDelegateName);
            acceptance.ClaimNumber = final ? SupervisionRules.Clean(dto.ClaimNumber) : null;
            acceptance.ClaimDate = final ? dto.ClaimDate?.Date : null;
        }

        private async Task<int> CommitteeAsync(SupervisionDocument document, int? chosenId)
        {
            var (contractId, committee, current) = (document.ContractId!.Value, SupervisionAcceptanceRules.CommitteeOf(document.Kind), document.Acceptance!.CommitteeDocumentId);
            if (chosenId is int id and > 0)
                return id == current || await _service.IsCommitteeAsync(id, contractId, committee) ? id
                    : throw new KeyNotFoundException("قرار تشكيل اللجنة غير موجود على هذا العقد");
            if (current > 0) return current;
            return await _service.GetCommitteeAsync(contractId, committee)
                ?? throw new InvalidOperationException($"لا {SupervisionRules.Name(committee)} لهذا العقد — أضفه أولاً: أعضاؤه هم من يوقّع المحضر");
        }

        // ════════════════════ الـ DTO ════════════════════

        private static void Complete(SupervisionAcceptanceDto dto)
        {
            dto.ResultName = SupervisionRules.Name((SupervisionAcceptanceResult)dto.Result);
            dto.CommitteeStatusName = SupervisionRules.Name((SupervisionDocumentStatus)dto.CommitteeStatus);
            dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);
            if (dto.Document.Kind != (int)SupervisionDocumentKind.FinalAcceptance) return;
            (dto.WarrantyStart, dto.WarrantyEnd) = (dto.Document.Contract!.WarrantyStart, dto.Document.Contract.WarrantyEnd);
        }

        public async Task<List<SupervisionAcceptanceDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var items = SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);
            items.ForEach(Complete);
            return items;
        }

        public async Task<SupervisionAcceptanceDto> DetailAsync(int id, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(id, viewer);
            var dto = (await _service.GetDtosAsync([id])).GetValueOrDefault(id) ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.ProvisionalAcceptance);
            dto.Document = header;
            Complete(dto);
            var kind = (SupervisionDocumentKind)header.Kind;
            header.Members = await _documents.MembersAsync(dto.CommitteeDocumentId, SupervisionAcceptanceRules.CommitteeOf(kind), header.BranchId);
            // المؤرشف حُسم: لا يعنيه ما نقص قبله
            if (header.Status == (int)SupervisionDocumentStatus.Archived) return dto;
            if (header.DocumentDate < dto.InspectionDate) header.Warnings.Add($"تاريخ المحضر قبل يوم الكشف ({dto.InspectionDate:yyyy/MM/dd})");
            if (dto.CommitteeDate > dto.InspectionDate) header.Warnings.Add($"يوم الكشف قبل قرار تشكيل اللجنة ({dto.CommitteeDate:yyyy/MM/dd})");
            if (kind == SupervisionDocumentKind.FinalAcceptance) await AddFinalWarningsAsync(dto);
            else await AddProvisionalWarningsAsync(dto);
            return dto;
        }

        // ════════════════════ التنبيهات ════════════════════

        private async Task AddProvisionalWarningsAsync(SupervisionAcceptanceDto dto)
        {
            var (warnings, contract) = (dto.Document.Warnings, dto.Document.Contract!);
            var rows = await _service.GetProgressAsync(contract.Id, [.. SupervisionAcceptanceRules.Reports, SupervisionDocumentKind.PenaltyLetter]);
            var archived = rows.Where(r => r.Status == SupervisionDocumentStatus.Archived).Select(r => r.Kind).ToHashSet();
            var missing = SupervisionAcceptanceRules.Reports.Where(k => !archived.Contains(k)).Select(SupervisionRules.Name).ToList();
            if (missing.Count > 0) warnings.Add($"لم يُؤرشف لهذا العقد: {string.Join("، ", missing)}");
            if (await _headers.CountOpenFindingsAsync(contract.Id) is > 0 and var open) warnings.Add($"ملاحظات ما زالت مفتوحة على العقد: {open}");
            if (contract.ActualEndDate is DateTime ended && contract.PlannedEndDate is DateTime planned && ended > planned
                && rows.All(r => r.Kind != SupervisionDocumentKind.PenaltyLetter))
                warnings.Add($"تأخر انتهاء الأعمال {SupervisionRules.DaysText((ended - planned).Days)} ولا كتاب غرامة للعقد");
            if (dto.WarrantyStart is DateTime start && dto.WarrantyEnd is DateTime end && end != start.AddMonths(dto.WarrantyMonths))
                warnings.Add($"فترة الضمان غير مدته في العقد ({dto.WarrantyMonths} شهراً)");
        }

        private async Task AddFinalWarningsAsync(SupervisionAcceptanceDto dto)
        {
            var warnings = dto.Document.Warnings;
            if (dto.InspectionDate < dto.WarrantyEnd) warnings.Add($"يوم الكشف قبل انتهاء الضمان ({dto.WarrantyEnd:yyyy/MM/dd})");
            if (dto.Result == (int)SupervisionAcceptanceResult.Rejected) return;
            var left = (await _service.GetUnarchivedAsync(dto.Document.Contract!.Id, dto.Document.Id)).Where(d => !SupervisionDocumentRules.OutlivesContract(d.Kind)).ToList();
            if (left.Count > 0)
                warnings.Add($"وثائق على العقد لم تُؤرشف، ولا تُؤرشف بعد استلامه النهائي: {left.Count} ({string.Join("، ", left.Take(5).Select(d => d.Number))}{(left.Count > 5 ? "، …" : string.Empty)})");
        }
    }
}

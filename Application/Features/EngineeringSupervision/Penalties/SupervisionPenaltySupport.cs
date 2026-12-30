using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Penalties
{
    /// <summary>ما تتشاركه عمليات كتب الغرامات: تطبيق النموذج، وتجميد الأرقام عند الإرسال، والـ DTO بتنبيهاته</summary>
    public class SupervisionPenaltySupport
    {
        private readonly ISupervisionPenaltyService _service;
        private readonly ISupervisionDocumentService _headers;
        private readonly ISupervisionChangeService _changes;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionPenaltySupport(ISupervisionPenaltyService service, ISupervisionDocumentService headers, ISupervisionChangeService changes,
            SupervisionDocumentSupport documents)
        {
            _service = service;
            _headers = headers;
            _changes = changes;
            _documents = documents;
        }

        public static void Apply(SupervisionPenaltyFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var penalty = document.Penalty!;
            penalty.StatementsTotal = dto.StatementsTotal;
            SupervisionPenaltyRules.Calculate(penalty, document.Contract!, dto.DelayTo);
        }

        /// <summary>الغرامة عن تأخير العقد كله، فكتاب واحد لكل عقد (وفهرس فريد يحرسه)</summary>
        public async Task EnsureOnlyAsync(int contractId)
        {
            if (await _headers.GetOtherAsync(contractId, SupervisionDocumentKind.PenaltyLetter, exceptId: 0) is { } other)
                throw new InvalidOperationException($"للعقد كتاب غرامة: {other.Number} ({SupervisionRules.Name(other.Status)}) — عدّله بدل كتابة كتاب ثانٍ");
        }

        /// <summary>عند الإرسال للتوقيع: الأرقام من العقد كما هو الآن (قد يتغير انتهاء أعماله أو يُعتمد له أمر تغيير بعد كتابة المسودة)</summary>
        public static void Freeze(SupervisionDocument document) =>
            SupervisionPenaltyRules.Calculate(document.Penalty!, document.Contract!, document.Penalty!.DelayTo);

        // ════════════════════ الـ DTO ════════════════════

        public static T Complete<T>(T dto) where T : SupervisionPenaltyCalculationDto
        {
            dto.EffectiveDays = SupervisionPenaltyRules.EffectiveDays(dto.CalendarDays, dto.FridayDays, dto.JustifiedDays);
            dto.IsCapped = dto.AppliedPercent == dto.CapPercent;
            dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);
            return dto;
        }

        public static SupervisionPenaltyCalculationDto ToDto(SupervisionPenalty penalty, SupervisionCurrency currency) => Complete(new SupervisionPenaltyCalculationDto
        {
            DelayFrom = penalty.DelayFrom,
            DelayTo = penalty.DelayTo,
            CalendarDays = penalty.CalendarDays,
            FridayDays = penalty.FridayDays,
            JustifiedDays = penalty.JustifiedDays,
            DailyPercent = penalty.DailyPercent,
            DoublesEveryDays = penalty.DoublesEveryDays,
            CapPercent = penalty.CapPercent,
            AppliedPercent = penalty.AppliedPercent,
            ContractValue = penalty.ContractValue,
            StatementsTotal = penalty.StatementsTotal,
            BaseAmount = penalty.BaseAmount,
            Amount = penalty.Amount,
            Currency = (int)currency
        });

        public async Task<List<SupervisionPenaltyDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var items = SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);
            items.ForEach(i => Complete(i));
            return items;
        }

        public async Task<SupervisionPenaltyDto> DetailAsync(SupervisionDocument document, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(document.Id, viewer);
            var dto = Complete((await _service.GetDtosAsync([document.Id])).GetValueOrDefault(document.Id)
                ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.PenaltyLetter));
            dto.Document = header;
            if (dto.StatementsTotal == null) header.Warnings.Add("لم يُكتب مجموع الكشوف النهائية — حُسبت الغرامة من قيمة العقد");
            var contract = document.Contract!;
            if (document.Status is SupervisionDocumentStatus.Draft or SupervisionDocumentStatus.Rejected
                && (SupervisionRules.PlannedEnd(contract.CommencementDate, contract.CurrentDurationDays), contract.CurrentValue, contract.JustifiedDays) != (dto.DelayFrom, dto.ContractValue, dto.JustifiedDays))
                header.Warnings.Add("تغيّرت مدة العقد أو قيمته أو أيامه المبررة بعد كتابة المسودة — تُحسب الغرامة من جديد عند الإرسال");
            if (document.Status is SupervisionDocumentStatus.Draft or SupervisionDocumentStatus.Rejected or SupervisionDocumentStatus.PendingSignatures
                && await _changes.GetUndecidedAsync(contract.Id) is { Count: > 0 } orders)
                header.Warnings.Add($"للعقد أوامر تغيير لم تُعتمد بعد: {string.Join("، ", orders)} — لا يُعتمد أمر بعد إرسال كتاب الغرامة");
            if (contract.Status == SupervisionContractStatus.Terminated) return dto;
            if (dto.IsCapped) header.Warnings.Add($"بلغت الغرامة سقفها ({SupervisionChanges.Number(dto.CapPercent)}%) — يُنظر في فسخ العقد");
            if (contract.MaxDelayDays is int limit && dto.EffectiveDays > limit)
                header.Warnings.Add($"التأخير ({SupervisionRules.DaysText(dto.EffectiveDays)}) أكبر من الحد المتفق عليه في العقد ({SupervisionRules.DaysText(limit)}) — يُنظر في فسخه");
            return dto;
        }
    }
}

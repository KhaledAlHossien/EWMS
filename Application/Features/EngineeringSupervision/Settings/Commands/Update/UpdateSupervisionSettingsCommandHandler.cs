using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Settings.Commands.Update
{
    /// <summary>يحفظ إعدادات الفرع (أول حفظ ينشئ سطرها). العقود القائمة لا تتغيّر: لكل عقد نسخته من الشروط</summary>
    public class UpdateSupervisionSettingsCommandHandler : IRequestHandler<UpdateSupervisionSettingsCommand, SupervisionSettingsDto>
    {
        private readonly ISupervisionSettingsService _service;
        private readonly SupervisionSettingsSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionSettingsCommandHandler(ISupervisionSettingsService service, SupervisionSettingsSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionSettingsDto> Handle(UpdateSupervisionSettingsCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var branchId = SupervisionSettingsSupport.ResolveBranch(viewer, dto.BranchId);

            var saved = await _service.GetAsync(branchId);
            var settings = saved ?? SupervisionRules.DefaultSettings(branchId);
            // فتح النموذج قبل أول حفظ ثم حفظ غيره: القيم التي رآها ليست المحفوظة
            if (saved != null && dto.RowVersion is not { Length: > 0 })
                throw new InvalidOperationException("حفظ مستخدم آخر إعدادات الفرع بعد أن فتحت الصفحة — أعد تحميلها ثم أعد المحاولة");

            var contracting = dto.Contracting ?? SupervisionSettingsSupport.Contracting(settings);
            var changes = Changes(settings, dto, contracting);
            SupervisionRules.CopyTerms(dto.Terms, settings);
            settings.StaleProjectDays = dto.StaleProjectDays;
            settings.VisitEntryDays = dto.VisitEntryDays;
            settings.ContractorStartDays = dto.ContractorStartDays ?? settings.ContractorStartDays;
            settings.GuaranteeFirstAlertDays = dto.GuaranteeFirstAlertDays;
            settings.GuaranteeSecondAlertDays = dto.GuaranteeSecondAlertDays;
            SupervisionSettingsSupport.Apply(contracting, settings);
            settings.UpdatedByUserId = viewer.Id;
            settings.UpdatedAt = DateTime.Now;
            await _service.SaveAsync(settings, isNew: saved == null, dto.RowVersion);

            await _kit.LogAsync(branchId, null, SupervisionEntityType.Settings, branchId, SupervisionLogAction.Edited,
                "عدّل إعدادات الإشراف", changes.Text ?? "ثبّت القيم الافتراضية");
            var fresh = await _service.GetAsync(branchId);
            return await _support.ToDtoAsync(fresh!, isSaved: true, viewer);
        }

        private static SupervisionChanges Changes(SupervisionSettings before, SupervisionSettingsFormDto after, SupervisionContractingSettingsDto contracting) => new SupervisionChanges()
            .Add("الغرامة اليومية %", before.DailyPenaltyPercent, after.Terms.DailyPenaltyPercent)
            .Add("تتضاعف كل (يوم)", before.PenaltyDoublesEveryDays, after.Terms.PenaltyDoublesEveryDays)
            .Add("سقف الغرامة %", before.PenaltyCapPercent, after.Terms.PenaltyCapPercent)
            .Add("أقصى تأخير (يوم)", before.MaxDelayDays, after.Terms.MaxDelayDays)
            .Add("التأمين النهائي %", before.FinalGuaranteePercent, after.Terms.FinalGuaranteePercent)
            .Add("المحتجز %", before.RetentionPercent, after.Terms.RetentionPercent)
            .Add("حد أوامر التغيير %", before.ChangeLimitPercent, after.Terms.ChangeLimitPercent)
            .Add("الضمان (شهر)", before.WarrantyMonths, after.Terms.WarrantyMonths)
            .Add("تنبيه مشروع بلا تحديث (يوم)", before.StaleProjectDays, after.StaleProjectDays)
            .Add("مهلة إدخال الزيارة (يوم)", before.VisitEntryDays, after.VisitEntryDays)
            .Add("مهلة بدء المقاول بعد المباشرة (يوم)", before.ContractorStartDays, after.ContractorStartDays ?? before.ContractorStartDays)
            .Add("تنبيه الكفالة الأول (يوم)", before.GuaranteeFirstAlertDays, after.GuaranteeFirstAlertDays)
            .Add("تنبيه الكفالة الثاني (يوم)", before.GuaranteeSecondAlertDays, after.GuaranteeSecondAlertDays)
            .Add("أقل مدة إعلان (يوم)", before.MinAnnouncementDays, contracting.MinAnnouncementDays)
            .Add("مدة الالتزام بالعرض (يوم)", before.OfferValidityDays, contracting.OfferValidityDays)
            .Add("نجاح الوثائق", before.DocsPassScore, contracting.DocsPassScore)
            .Add("النجاح الفني", before.TechnicalPassScore, contracting.TechnicalPassScore)
            .Add("وزن الفني %", before.TechnicalWeightPercent, contracting.TechnicalWeightPercent)
            .Add("مهلة الاعتراض (يوم)", before.ObjectionDays, contracting.ObjectionDays)
            .Add("مدة لجنة الفض (شهر)", before.CommitteeValidityMonths, contracting.CommitteeValidityMonths)
            .Add("مهلة إنجاز الخطوة (يوم)", before.StepTargetDays, contracting.StepTargetDays ?? before.StepTargetDays);
    }
}

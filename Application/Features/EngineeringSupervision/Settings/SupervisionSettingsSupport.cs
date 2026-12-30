using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Settings
{
    /// <summary>ما يتشاركه عرض الإعدادات وتعديلها: أي فرع، وبناء الـ DTO (المحفوظ أو الافتراضي)</summary>
    public class SupervisionSettingsSupport
    {
        private readonly ISupervisionLookupService _lookups;

        public SupervisionSettingsSupport(ISupervisionLookupService lookups) => _lookups = lookups;

        /// <summary>فرع المستخدم، ومن يتصفح المؤسسة يختاره (403 لفرع غير فرعه)</summary>
        public static int ResolveBranch(Viewer viewer, int? branchId)
        {
            var branch = SupervisionRules.BranchForNew(viewer, branchId);
            if (branchId != null) SupervisionRules.EnsureInScope(viewer, branchId.Value);
            return branch;
        }

        public static SupervisionContractingSettingsDto Contracting(SupervisionSettings settings) => new()
        {
            MinAnnouncementDays = settings.MinAnnouncementDays,
            OfferValidityDays = settings.OfferValidityDays,
            DocsPassScore = settings.DocsPassScore,
            TechnicalPassScore = settings.TechnicalPassScore,
            TechnicalWeightPercent = settings.TechnicalWeightPercent,
            ObjectionDays = settings.ObjectionDays,
            CommitteeValidityMonths = settings.CommitteeValidityMonths,
            StepTargetDays = settings.StepTargetDays
        };

        public static void Apply(SupervisionContractingSettingsDto dto, SupervisionSettings settings)
        {
            settings.MinAnnouncementDays = dto.MinAnnouncementDays;
            settings.OfferValidityDays = dto.OfferValidityDays;
            settings.DocsPassScore = dto.DocsPassScore;
            settings.TechnicalPassScore = dto.TechnicalPassScore;
            settings.TechnicalWeightPercent = dto.TechnicalWeightPercent;
            settings.ObjectionDays = dto.ObjectionDays;
            settings.CommitteeValidityMonths = dto.CommitteeValidityMonths;
            settings.StepTargetDays = dto.StepTargetDays ?? settings.StepTargetDays;
        }

        public async Task<SupervisionSettingsDto> ToDtoAsync(SupervisionSettings settings, bool isSaved, Viewer viewer)
        {
            var terms = new SupervisionTermsDto();
            SupervisionRules.CopyTerms(settings, terms);
            return new SupervisionSettingsDto
            {
                BranchId = settings.BranchId,
                BranchName = await _lookups.GetBranchNameAsync(settings.BranchId) ?? throw new KeyNotFoundException("الفرع غير موجود"),
                IsSaved = isSaved,
                Terms = terms,
                StaleProjectDays = settings.StaleProjectDays,
                VisitEntryDays = settings.VisitEntryDays,
                ContractorStartDays = settings.ContractorStartDays,
                GuaranteeFirstAlertDays = settings.GuaranteeFirstAlertDays,
                GuaranteeSecondAlertDays = settings.GuaranteeSecondAlertDays,
                Contracting = Contracting(settings),
                UpdatedByName = isSaved ? settings.UpdatedBy?.FullName : null,
                UpdatedAt = settings.UpdatedAt,
                RowVersion = isSaved ? settings.RowVersion : null,
                CanEdit = SupervisionRules.Can(viewer, SupervisionPermissions.EditSettings, settings.BranchId)
            };
        }
    }
}

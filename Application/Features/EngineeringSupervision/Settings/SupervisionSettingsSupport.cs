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
                GuaranteeFirstAlertDays = settings.GuaranteeFirstAlertDays,
                GuaranteeSecondAlertDays = settings.GuaranteeSecondAlertDays,
                UpdatedByName = isSaved ? settings.UpdatedBy?.FullName : null,
                UpdatedAt = settings.UpdatedAt,
                RowVersion = isSaved ? settings.RowVersion : null,
                CanEdit = SupervisionRules.Can(viewer, SupervisionPermissions.EditSettings, settings.BranchId)
            };
        }
    }
}

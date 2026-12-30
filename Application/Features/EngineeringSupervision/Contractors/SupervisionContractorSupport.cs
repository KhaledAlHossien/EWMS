using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Evaluations;
using Application.Features.EngineeringSupervision.Warnings;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Contractors
{
    /// <summary>ما تتشاركه عمليات المقاولين: التحميل، منع التكرار، تطبيق النموذج، وبناء الـ DTO. السجل مشترك بلا حدّ فرع</summary>
    public class SupervisionContractorSupport
    {
        private readonly ISupervisionContractorService _service;
        private readonly ISupervisionEvaluationService _evaluations;
        private readonly ISupervisionWarningService _warnings;

        public SupervisionContractorSupport(ISupervisionContractorService service, ISupervisionEvaluationService evaluations, ISupervisionWarningService warnings)
        {
            _service = service;
            _evaluations = evaluations;
            _warnings = warnings;
        }

        public async Task<SupervisionContractor> LoadAsync(int id) =>
            await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("المقاول غير موجود");

        public async Task EnsureUniqueAsync(SupervisionContractorFormDto dto, int? excludeId = null)
        {
            var (byNationalId, byRegister) = await _service.FindDuplicatesAsync(
                SupervisionRules.Clean(dto.NationalId), SupervisionRules.Clean(dto.CommercialRegister), excludeId);
            if (byNationalId != null) throw new InvalidOperationException($"الرقم الوطني مسجّل للمقاول «{byNationalId}»");
            if (byRegister != null) throw new InvalidOperationException($"رقم السجل التجاري مسجّل للمقاول «{byRegister}»");
        }

        public static void Apply(SupervisionContractorFormDto dto, SupervisionContractor entity)
        {
            entity.Kind = (SupervisionContractorKind)dto.Kind;
            entity.Name = dto.Name.Trim();
            entity.CompanyName = SupervisionRules.Clean(dto.CompanyName);
            entity.NationalId = SupervisionRules.Clean(dto.NationalId);
            entity.Phone = SupervisionRules.Clean(PhoneRules.ToStored(dto.Phone));
            entity.Address = SupervisionRules.Clean(dto.Address);
            entity.Specialty = SupervisionRules.Clean(dto.Specialty);
            entity.CommercialRegister = SupervisionRules.Clean(dto.CommercialRegister);
            entity.CommercialRegisterExpiry = dto.CommercialRegisterExpiry?.Date;
            entity.UnionMembership = SupervisionRules.Clean(dto.UnionMembership);
            entity.UnionMembershipExpiry = dto.UnionMembershipExpiry?.Date;
            entity.FinancialCapacityUsd = dto.FinancialCapacityUsd;
            entity.Notes = SupervisionRules.Clean(dto.Notes);
        }

        /// <summary>الأسماء العربية والأهلية والتنبيهات والأعلام، وتقييم المقاول وإنذاراته لمن يراها</summary>
        public async Task<List<SupervisionContractorDto>> CompleteAsync(List<SupervisionContractorDto> items, Viewer viewer)
        {
            var today = DateTime.Today;
            foreach (var item in items) Complete(item, viewer, today);
            if (items.Count == 0) return items;
            var ids = items.Select(i => i.Id).ToList();
            if (viewer.Has(SupervisionPermissions.ViewEvaluations))
            {
                var ratings = (await _evaluations.GetRatingsAsync(ids)).ToLookup(r => r.ContractorId);
                foreach (var item in items) item.Rating = SupervisionEvaluationRules.Rating(ratings[item.Id].ToList());
            }
            if (viewer.Has(SupervisionPermissions.ViewWarnings))
            {
                var letters = (await _warnings.GetForContractorsAsync(ids)).ToLookup(w => w.ContractorId);
                foreach (var item in items) item.WarningLetters = SupervisionWarningRules.Summary(letters[item.Id].ToList());
            }
            return items;
        }

        private static void Complete(SupervisionContractorDto dto, Viewer viewer, DateTime today)
        {
            var status = (SupervisionContractorStatus)dto.Status;
            dto.KindName = SupervisionRules.Name((SupervisionContractorKind)dto.Kind);
            dto.StatusName = SupervisionRules.Name(status);
            dto.IsEligible = SupervisionRules.IsEligible(status, dto.StatusUntil, today);
            dto.Warnings = SupervisionRules.ContractorWarnings(dto.CommercialRegisterExpiry, dto.UnionMembershipExpiry, today);
            dto.CanEdit = viewer.Has(SupervisionPermissions.EditContractor);
            dto.CanDelete = dto.ContractsCount == 0 && viewer.Has(SupervisionPermissions.DeleteContractor);
            dto.CanChangeStatus = viewer.Has(SupervisionPermissions.ChangeContractorStatus);
        }

        public async Task<SupervisionContractorDto> DetailAsync(int id, Viewer viewer) =>
            (await CompleteAsync([await _service.GetDtoAsync(id) ?? throw new KeyNotFoundException("المقاول غير موجود")], viewer))[0];
    }
}

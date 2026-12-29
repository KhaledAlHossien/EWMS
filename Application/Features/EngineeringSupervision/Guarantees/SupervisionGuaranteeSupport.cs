using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Guarantees
{
    /// <summary>ما تتشاركه عمليات التأمينات: التحميل بالحدّ، تطبيق النموذج، والـ DTO بأسمائه وأعلامه</summary>
    public class SupervisionGuaranteeSupport
    {
        private readonly ISupervisionGuaranteeService _service;
        private readonly SupervisionKit _kit;

        public SupervisionGuaranteeSupport(ISupervisionGuaranteeService service, SupervisionKit kit)
        {
            _service = service;
            _kit = kit;
        }

        public async Task<SupervisionGuarantee> LoadAsync(int id, Viewer viewer)
        {
            var guarantee = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("التأمين غير موجود");
            SupervisionRules.EnsureInScope(viewer, ProjectOf(guarantee).BranchId);
            return guarantee;
        }

        /// <summary>للتعديل والحذف: محجوز ومشروعه مفتوح (والعقد قد يكون انتهى: تمديد كفالة حتى تُعاد)</summary>
        public async Task<SupervisionGuarantee> LoadHeldAsync(int id, Viewer viewer)
        {
            var guarantee = await LoadAsync(id, viewer);
            SupervisionRules.EnsureOpen(ProjectOf(guarantee));
            if (guarantee.Status != SupervisionGuaranteeStatus.Held)
                throw new InvalidOperationException($"التأمين {SupervisionRules.Name(guarantee.Status)} — تراجع عن القرار أولاً");
            return guarantee;
        }

        public static void Apply(SupervisionGuaranteeFormDto dto, SupervisionGuarantee guarantee)
        {
            guarantee.Kind = (SupervisionGuaranteeKind)dto.Kind;
            guarantee.Form = (SupervisionGuaranteeForm)dto.Form;
            guarantee.Number = SupervisionRules.Clean(dto.Number);
            guarantee.BankName = SupervisionRules.Clean(dto.BankName);
            guarantee.Amount = dto.Amount;
            guarantee.Currency = (SupervisionCurrency)dto.Currency;
            guarantee.IssueDate = dto.IssueDate.Date;
            guarantee.ExpiryDate = dto.ExpiryDate?.Date;
        }

        /// <summary>مشروع العقد أو مشروع عملية التعاقد</summary>
        public static SupervisionProject ProjectOf(SupervisionGuarantee guarantee) => guarantee.Contract?.Project ?? guarantee.Bid!.Tender.Project;

        /// <summary>تأمين عقد بأي نوع، وتأمين عرض أولي دائماً (قيد CHECK)</summary>
        public static void EnsureKind(SupervisionGuarantee guarantee)
        {
            if (guarantee.BidId != null && guarantee.Kind != SupervisionGuaranteeKind.Initial)
                throw new InvalidOperationException("تأمين العرض أولي — التأمين النهائي يُضاف إلى العقد بعد الترسية");
        }

        public static string Label(SupervisionGuarantee guarantee) =>
            SupervisionRules.GuaranteeLabel(guarantee.Kind, guarantee.Form, guarantee.Number, (guarantee.Contract?.Contractor ?? guarantee.Bid!.Contractor).Name);

        /// <summary>ما يجعل الإفراج عنه الآن يحتاج سبباً (null = لا يحتاج)</summary>
        public static string? ReleaseProblem(SupervisionGuarantee guarantee) =>
            guarantee.Contract is { } contract
                ? SupervisionRules.ReleaseNeedsReason(guarantee.Kind, contract.Status)
                    ? $"العقد {SupervisionRules.Name(contract.Status)} ولم يُستلم نهائياً — اكتب سبب الإفراج عن تأمينه النهائي" : null
                : SupervisionTenderRules.StillCompeting(guarantee.Bid!.Tender.Status, guarantee.Bid.Status)
                    ? "العرض ما زال في عملية التعاقد — اكتب سبب الإفراج عن تأمينه" : null;

        // ════════════════════ الـ DTO ════════════════════

        public async Task<SupervisionGuaranteeDto> DetailAsync(int id, Viewer viewer) =>
            await CompleteAsync(await _service.GetDtoAsync(id) ?? throw new KeyNotFoundException("التأمين غير موجود"), viewer);

        public async Task<SupervisionGuaranteeDto> CompleteAsync(SupervisionGuaranteeDto dto, Viewer viewer)
        {
            var status = (SupervisionGuaranteeStatus)dto.Status;
            var project = (SupervisionProjectStatus)dto.ProjectStatus;
            var held = status == SupervisionGuaranteeStatus.Held;
            dto.KindName = SupervisionRules.Name((SupervisionGuaranteeKind)dto.Kind);
            dto.FormName = SupervisionRules.Name((SupervisionGuaranteeForm)dto.Form);
            dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);
            dto.StatusName = SupervisionRules.Name(status);
            if (held && dto.ExpiryDate is DateTime expiry)
            {
                dto.DaysToExpiry = (expiry.Date - DateTime.Today).Days;
                dto.ExpiringSoon = dto.DaysToExpiry <= (await _kit.SettingsAsync(dto.BranchId)).GuaranteeFirstAlertDays;
            }

            bool Can(string permission) => SupervisionRules.Can(viewer, permission, dto.BranchId);
            var open = SupervisionRules.IsOpen(project);
            dto.CanAttach = open && Can(SupervisionPermissions.EditGuarantee);
            dto.CanEdit = held && dto.CanAttach;
            dto.CanDelete = held && open && dto.AttachmentsCount == 0 && Can(SupervisionPermissions.DeleteGuarantee);
            dto.AllowedStatuses = SupervisionRules.CanDecideGuarantees(project) && Can(SupervisionPermissions.DecideGuarantee)
                ? SupervisionRules.NextStatuses(status).Select(s => (int)s).ToList()
                : [];
            dto.ReleaseNeedsReason = held && (dto.ContractStatus is int contract
                ? SupervisionRules.ReleaseNeedsReason((SupervisionGuaranteeKind)dto.Kind, (SupervisionContractStatus)contract)
                : SupervisionTenderRules.StillCompeting((SupervisionTenderStatus)dto.TenderStatus!, (SupervisionBidStatus)dto.BidStatus!));
            return dto;
        }
    }
}

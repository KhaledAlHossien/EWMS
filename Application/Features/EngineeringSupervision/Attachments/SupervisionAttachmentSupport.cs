using Application.Common;
using Application.Features.EngineeringSupervision.Contractors;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Guarantees;
using Application.Features.EngineeringSupervision.Projects;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Attachments
{
    /// <summary>
    /// ما تتشاركه عمليات المرفقات. العرض بصلاحية عرض المالك، والرفع والتعديل والحذف بصلاحية تعديله ما دام المشروع مفتوحاً
    /// (ولو كان العقد موقّعاً أو الكفالة مفرجاً عنها)، والحدّ مشاريع فرعه.
    /// </summary>
    public class SupervisionAttachmentSupport
    {
        private readonly ISupervisionAttachmentService _service;
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionContractorSupport _contractors;
        private readonly SupervisionGuaranteeSupport _guarantees;
        private readonly SupervisionKit _kit;

        public SupervisionAttachmentSupport(ISupervisionAttachmentService service, SupervisionProjectSupport projects, SupervisionContractSupport contracts,
            SupervisionContractorSupport contractors, SupervisionGuaranteeSupport guarantees, SupervisionKit kit)
        {
            _service = service;
            _projects = projects;
            _contracts = contracts;
            _contractors = contractors;
            _guarantees = guarantees;
            _kit = kit;
        }

        public async Task<SupervisionAttachmentOwner> OwnerAsync(SupervisionEntityType type, int id, Viewer viewer)
        {
            switch (type)
            {
                case SupervisionEntityType.Project:
                    return new(type, id, await _projects.LoadAsync(id, viewer), "المشروع", SupervisionPermissions.ViewProjects, SupervisionPermissions.EditProject);
                case SupervisionEntityType.Contract:
                    var contract = await _contracts.LoadAsync(id, viewer);
                    return new(type, id, contract.Project, $"العقد {SupervisionContractSupport.Label(contract)}",
                        SupervisionPermissions.ViewContracts, SupervisionPermissions.EditContract);
                case SupervisionEntityType.Guarantee:
                    var guarantee = await _guarantees.LoadAsync(id, viewer);
                    return new(type, id, guarantee.Contract!.Project, SupervisionGuaranteeSupport.Label(guarantee),
                        SupervisionPermissions.ViewGuarantees, SupervisionPermissions.EditGuarantee);
                case SupervisionEntityType.Contractor:
                    var contractor = await _contractors.LoadAsync(id);
                    return new(type, id, null, $"المقاول {contractor.Name}", SupervisionPermissions.ViewContractors, SupervisionPermissions.EditContractor);
                default:
                    throw new InvalidOperationException("صاحب المرفق غير مدعوم");
            }
        }

        public Task<SupervisionAttachmentOwner> OwnerAsync(SupervisionAttachment attachment, Viewer viewer) =>
            attachment.ContractId is int contractId ? OwnerAsync(SupervisionEntityType.Contract, contractId, viewer)
            : attachment.GuaranteeId is int guaranteeId ? OwnerAsync(SupervisionEntityType.Guarantee, guaranteeId, viewer)
            : attachment.ContractorId is int contractorId ? OwnerAsync(SupervisionEntityType.Contractor, contractorId, viewer)
            : OwnerAsync(SupervisionEntityType.Project, attachment.ProjectId!.Value, viewer);

        public async Task<SupervisionAttachment> LoadAsync(int id) =>
            await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("المرفق غير موجود");

        public static void EnsureCanView(SupervisionAttachmentOwner owner, Viewer viewer)
        {
            if (!viewer.Has(owner.ViewPermission)) throw new UnauthorizedAccessException("لا تملك صلاحية عرض مرفقات هذا السجل");
        }

        public static bool CanWrite(SupervisionAttachmentOwner owner, Viewer viewer) =>
            viewer.Has(owner.EditPermission) && (owner.Project == null || SupervisionRules.IsOpen(owner.Project.Status));

        public static void EnsureCanWrite(SupervisionAttachmentOwner owner, Viewer viewer)
        {
            if (!viewer.Has(owner.EditPermission)) throw new UnauthorizedAccessException("لا تملك صلاحية تعديل مرفقات هذا السجل");
            if (owner.Project != null) SupervisionRules.EnsureOpen(owner.Project);
        }

        /// <summary>مرفق مشروع أو عقد أو كفالة في سجل المشروع، ومرفق المقاول تعديل في سجل المقاول</summary>
        public Task LogAsync(SupervisionAttachmentOwner owner, int attachmentId, SupervisionLogAction action, string title, Viewer viewer, string? details = null) =>
            owner.Project == null
                ? _kit.LogAsync(viewer.User.BranchId, null, owner.Type, owner.Id, SupervisionLogAction.Edited, title, details)
                : _kit.LogAsync(owner.Project, SupervisionEntityType.Attachment, attachmentId, action, title, details);
    }
}

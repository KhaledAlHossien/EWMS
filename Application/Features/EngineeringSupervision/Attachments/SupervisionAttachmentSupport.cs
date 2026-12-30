using Application.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Changes;
using Application.Features.EngineeringSupervision.Contractors;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Documents;
using Application.Features.EngineeringSupervision.Guarantees;
using Application.Features.EngineeringSupervision.Projects;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Attachments
{
    /// <summary>
    /// ما تتشاركه عمليات المرفقات. العرض بصلاحية عرض المالك، والرفع والتعديل والحذف بصلاحية تعديله ما دام المشروع مفتوحاً
    /// (ولو كان العقد موقّعاً أو الكفالة مفرجاً عنها أو الوثيقة مؤرشفة، إلا آخر صورة موقّعة لها أو آخر دراسة تبريرية)، والحدّ مشاريع فرعه. ومن خرج إلى
    /// زيارة وله إدخال نتائجها يرفع صورها.
    /// </summary>
    public class SupervisionAttachmentSupport
    {
        private readonly ISupervisionAttachmentService _service;
        private readonly ISupervisionFindingService _findings;
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionContractorSupport _contractors;
        private readonly SupervisionGuaranteeSupport _guarantees;
        private readonly SupervisionDocumentSupport _documents;
        private readonly SupervisionTenderSupport _tenders;
        private readonly SupervisionKit _kit;

        public SupervisionAttachmentSupport(ISupervisionAttachmentService service, ISupervisionFindingService findings, SupervisionProjectSupport projects,
            SupervisionContractSupport contracts, SupervisionContractorSupport contractors, SupervisionGuaranteeSupport guarantees,
            SupervisionDocumentSupport documents, SupervisionTenderSupport tenders, SupervisionKit kit)
        {
            _service = service;
            _findings = findings;
            _projects = projects;
            _contracts = contracts;
            _contractors = contractors;
            _guarantees = guarantees;
            _documents = documents;
            _tenders = tenders;
            _kit = kit;
        }

        // ════════════════════ المالك ════════════════════

        public async Task<SupervisionAttachmentOwner> OwnerAsync(SupervisionEntityType type, int id, Viewer viewer)
        {
            switch (type)
            {
                case SupervisionEntityType.Project:
                    return new(type, id, await _projects.LoadAsync(id, viewer), "المشروع",
                        viewer.Has(SupervisionPermissions.ViewProjects), viewer.Has(SupervisionPermissions.EditProject));
                case SupervisionEntityType.Contract:
                    var contract = await _contracts.LoadAsync(id, viewer);
                    return new(type, id, contract.Project, $"العقد {SupervisionContractSupport.Label(contract)}",
                        viewer.Has(SupervisionPermissions.ViewContracts), viewer.Has(SupervisionPermissions.EditContract));
                case SupervisionEntityType.Guarantee:
                    var guarantee = await _guarantees.LoadAsync(id, viewer);
                    return new(type, id, SupervisionGuaranteeSupport.ProjectOf(guarantee), SupervisionGuaranteeSupport.Label(guarantee),
                        viewer.Has(SupervisionPermissions.ViewGuarantees), viewer.Has(SupervisionPermissions.EditGuarantee));
                case SupervisionEntityType.Contractor:
                    var contractor = await _contractors.LoadAsync(id);
                    return new(type, id, null, $"المقاول {contractor.Name}",
                        viewer.Has(SupervisionPermissions.ViewContractors), viewer.Has(SupervisionPermissions.EditContractor));
                case SupervisionEntityType.Document:
                    var document = await _documents.LoadAsync(id, viewer);   // يفحص صلاحية عرض نوعها
                    return new(type, id, document.Project, SupervisionDocumentSupport.Label(document), true,
                        viewer.Has(SupervisionDocumentRules.PermissionsOf(document.Kind).Edit)
                            || SupervisionDocumentRules.IsOwnVisit(document.Kind, SupervisionDocumentSupport.IsMine(document, viewer), viewer),
                        document);
                case SupervisionEntityType.Tender:
                    var tender = await _tenders.LoadAsync(id, viewer);
                    return new(type, id, tender.Project, $"عملية التعاقد {SupervisionTenderRules.Label(tender)}",
                        viewer.Has(SupervisionPermissions.ViewTenders), viewer.Has(SupervisionPermissions.EditTender));
                case SupervisionEntityType.Bid:
                    var bid = await _tenders.LoadBidAsync(id, viewer);
                    return new(type, id, bid.Tender.Project, $"عرض {bid.Contractor.Name} في {bid.Tender.Number}",
                        viewer.Has(SupervisionPermissions.ViewTenders), viewer.Has(SupervisionPermissions.ReceiveBid));
                default:
                    throw new InvalidOperationException("صاحب المرفق غير مدعوم");
            }
        }

        public Task<SupervisionAttachmentOwner> OwnerAsync(SupervisionAttachment attachment, Viewer viewer) =>
            attachment.DocumentId is int documentId ? OwnerAsync(SupervisionEntityType.Document, documentId, viewer)
            : attachment.ContractId is int contractId ? OwnerAsync(SupervisionEntityType.Contract, contractId, viewer)
            : attachment.GuaranteeId is int guaranteeId ? OwnerAsync(SupervisionEntityType.Guarantee, guaranteeId, viewer)
            : attachment.ContractorId is int contractorId ? OwnerAsync(SupervisionEntityType.Contractor, contractorId, viewer)
            : attachment.TenderId is int tenderId ? OwnerAsync(SupervisionEntityType.Tender, tenderId, viewer)
            : attachment.BidId is int bidId ? OwnerAsync(SupervisionEntityType.Bid, bidId, viewer)
            : OwnerAsync(SupervisionEntityType.Project, attachment.ProjectId!.Value, viewer);

        public async Task<SupervisionAttachment> LoadAsync(int id) =>
            await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("المرفق غير موجود");

        // ════════════════════ الصلاحيات ════════════════════

        public static void EnsureCanView(SupervisionAttachmentOwner owner)
        {
            if (!owner.CanView) throw new UnauthorizedAccessException("لا تملك صلاحية عرض مرفقات هذا السجل");
        }

        private static bool CanWrite(SupervisionAttachmentOwner owner) =>
            owner.CanEdit && (owner.Project == null || SupervisionRules.IsOpen(owner.Project.Status))
            && owner.Document?.Status != SupervisionDocumentStatus.Cancelled;

        public static void EnsureCanWrite(SupervisionAttachmentOwner owner)
        {
            if (!owner.CanEdit) throw new UnauthorizedAccessException("لا تملك صلاحية تعديل مرفقات هذا السجل");
            if (owner.Project != null) SupervisionRules.EnsureOpen(owner.Project);
            if (owner.Document?.Status == SupervisionDocumentStatus.Cancelled) throw new InvalidOperationException("الوثيقة ملغاة — لا تُعدَّل مرفقاتها");
        }

        /// <summary>آخر مرفق قامت عليه الوثيقة لا يُحذف ولا يُغيَّر نوعه</summary>
        public async Task EnsureKeepsLastAsync(SupervisionAttachmentOwner owner, SupervisionAttachment attachment)
        {
            if (KeptReason(owner, attachment.Kind) is string reason && await _service.CountForDocumentAsync(owner.Id, attachment.Kind) <= 1)
                throw new InvalidOperationException(reason);
        }

        /// <summary>الصورة الموقّعة لوثيقة مؤرشفة، والدراسة التبريرية لأمر تغيير أُرسل للتوقيع أو اعتُمد (null = يُحذف)</summary>
        private static string? KeptReason(SupervisionAttachmentOwner owner, SupervisionAttachmentKind kind) => (kind, owner.Document) switch
        {
            (SupervisionAttachmentKind.SignedDocument, { Status: SupervisionDocumentStatus.Archived }) => SupervisionAttachmentRules.LastScan,
            (SupervisionAttachmentKind.Justification, { Status: SupervisionDocumentStatus.Archived or SupervisionDocumentStatus.PendingSignatures, Change: { } change })
                when SupervisionChangeRules.ChangesContract(change) => SupervisionAttachmentRules.LastStudy,
            _ => null
        };

        /// <summary>أعلام كل مرفقات المالك</summary>
        public static List<SupervisionAttachmentDto> WithFlags(List<SupervisionAttachmentDto> files, SupervisionAttachmentOwner owner)
        {
            var canWrite = CanWrite(owner);
            foreach (var file in files)
            {
                file.CanEdit = canWrite;
                file.CanDelete = canWrite && (KeptReason(owner, (SupervisionAttachmentKind)file.Kind) == null || files.Count(f => f.Kind == file.Kind) > 1);
            }
            return files;
        }

        /// <summary>المرفق بعد رفعه أو تعديله، بأعلامه كما في القائمة</summary>
        public async Task<SupervisionAttachmentDto> DtoAsync(int id, SupervisionAttachmentOwner owner) =>
            WithFlags(await _service.GetForOwnerAsync(owner.Type, owner.Id), owner).FirstOrDefault(f => f.Id == id)
            ?? throw new KeyNotFoundException("المرفق لم يعد موجوداً: حُذف هو أو سجله في هذه اللحظة");

        // ════════════════════ الملاحظة ════════════════════

        /// <summary>صورة زيارة أو تقرير جودة توثّق ملاحظة من ملاحظات عقده (المخالفة أو معالجتها)</summary>
        public async Task<int?> FindingAsync(int? findingId, SupervisionAttachmentOwner owner)
        {
            if (findingId is not > 0) return null;
            if (owner.Document?.Kind is not (SupervisionDocumentKind.FieldVisit or SupervisionDocumentKind.QualityReport))
                throw new InvalidOperationException("ربط المرفق بملاحظة لمرفقات الزيارات وتقارير الجودة فقط");
            var finding = await _findings.GetOwnerAsync(findingId.Value);
            if (finding == null || finding.ContractId != owner.Document.ContractId) throw new KeyNotFoundException("الملاحظة غير موجودة على عقد هذه الوثيقة");
            return findingId;
        }

        // ════════════════════ السجل ════════════════════

        /// <summary>مرفق مشروع (أو ما في داخله) في سجل المشروع، ومرفق قرار لجنة فض في سجل فرعها، ومرفق المقاول تعديل في سجل المقاول</summary>
        public Task LogAsync(SupervisionAttachmentOwner owner, int attachmentId, SupervisionLogAction action, string title, Viewer viewer, string? details = null) =>
            // مرفق حُذف لا يُعرف بعدها لأي وثيقة كان: حذفه تعديل في سجل الوثيقة نفسها
            action == SupervisionLogAction.Deleted && owner.Document is { } held
                ? _kit.LogAsync(held.BranchId, held.ProjectId, SupervisionEntityType.Document, held.Id, SupervisionLogAction.Edited, title, details)
            : owner.Project != null ? _kit.LogAsync(owner.Project, SupervisionEntityType.Attachment, attachmentId, action, title, details)
            : owner.Document is { } document ? _kit.LogAsync(document.BranchId, null, SupervisionEntityType.Attachment, attachmentId, action, title, details)
            : _kit.LogAsync(viewer.User.BranchId, null, owner.Type, owner.Id, SupervisionLogAction.Edited, title, details);
    }
}

using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Attachments.Commands.Delete;
using Application.Features.EngineeringSupervision.Attachments.Commands.Upload;
using Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Create;
using Application.Features.EngineeringSupervision.Changes.Commands.Create;
using Application.Features.EngineeringSupervision.Changes.Queries.GetById;
using Application.Features.EngineeringSupervision.Warnings.Commands.Create;
using Application.Features.EngineeringSupervision.Warnings.Queries.GetById;
using Domain.Enums.EngineeringSupervision;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>أوامر التغيير بدراستها وتواقيعها، وملاحقها، وإنذارات المقاولين</summary>
internal sealed partial class SupervisionWorld
{
    /// <summary>أيام مبررة على العقد كما يتركها أمر معتمد (لاختبارات الغرامة التي لا تعنيها الأوامر)</summary>
    public void Justify(int contractId, int days) => Change(db => db.SupervisionContracts.Single(c => c.Id == contractId).JustifiedDays = days);

    // ════════════════════ أمر التغيير ════════════════════

    public static SupervisionContractChangeFormDto ChangeForm(int contractId, params SupervisionContractChangeLineFormDto[] lines) => new()
    {
        ContractId = contractId,
        DocumentDate = DateTime.Today,
        RequestedBy = (int)SupervisionChangeRequester.Owner,
        Reason = "طلب المالك",
        Lines = [.. lines]
    };

    public static SupervisionContractChangeLineFormDto Line(int itemId, decimal quantity) => new() { ContractItemId = itemId, QuantityChange = quantity };

    public static SupervisionContractChangeLineFormDto Added(string code, decimal quantity, decimal price, int? boqItemId = null) => new()
    {
        BoqItemId = boqItemId, Code = code, Description = $"وصف {code}", Unit = "م3", QuantityChange = quantity, UnitPrice = price, PriceReason = "ثلاثة عروض أسعار"
    };

    public Task<SupervisionContractChangeDto> AddChange(SupervisionContractChangeFormDto form, int user = Head) => As(user, new CreateSupervisionContractChangeCommand(form));

    public Task<SupervisionContractChangeDto> ChangeOf(int id, int user = Head) => As(user, new GetSupervisionContractChangeByIdQuery(id));

    /// <summary>الدراسة التبريرية لأمر التغيير</summary>
    public Task<SupervisionAttachmentDto> Justification(int changeId, int user = Head) =>
        As(user, new UploadSupervisionAttachmentCommand((int)SupervisionEntityType.Document, changeId, (int)SupervisionAttachmentKind.Justification, null, new BytesUpload("دراسة.pdf", Pdf)));

    /// <summary>وثيقة أُعيدت إلى مسودة تُحذف بعد مرفقاتها</summary>
    public async Task Unattach(int documentId)
    {
        foreach (var id in Read(db => db.SupervisionAttachments.Where(a => a.DocumentId == documentId).Select(a => a.Id).ToList()))
            await As(Head, new DeleteSupervisionAttachmentCommand(id));
    }

    /// <summary>أمر معتمد: بدراسته إن لزمته، وبتوقيعيه</summary>
    public async Task<SupervisionContractChangeDto> Changed(SupervisionContractChangeFormDto form)
    {
        var change = await AddChange(form);
        if (change.NeedsJustification) await Justification(change.Document.Id);
        await Approve(change.Document.Id);
        return await ChangeOf(change.Document.Id);
    }

    // ════════════════════ الملحق ════════════════════

    public Task<SupervisionContractAnnexDto> AddAnnex(int changeId, int user = Head) =>
        As(user, new CreateSupervisionContractAnnexCommand(new SupervisionContractAnnexFormDto { ChangeId = changeId, DocumentDate = DateTime.Today, Summary = "ملحق رقم 1" }));

    // ════════════════════ الإنذار ════════════════════

    public static SupervisionWarningFormDto WarningForm(int contractId, SupervisionWarningReason reason = SupervisionWarningReason.ExecutionDelay, int deadlineInDays = 10) => new()
    {
        ContractId = contractId,
        DocumentDate = DateTime.Today,
        Reason = (int)reason,
        RequiredAction = "ضاعف ورش العمل",
        Deadline = Day(deadlineInDays)
    };

    public Task<SupervisionWarningDto> AddWarning(SupervisionWarningFormDto form, int user = Head) => As(user, new CreateSupervisionWarningCommand(form));

    public Task<SupervisionWarningDto> WarningOf(int id, int user = Head) => As(user, new GetSupervisionWarningByIdQuery(id));

    public async Task<SupervisionWarningDto> Warned(SupervisionWarningFormDto form)
    {
        var warning = await AddWarning(form);
        await Approve(warning.Document.Id);
        return await WarningOf(warning.Document.Id);
    }

    /// <summary>إنذار مضت أيام على مهلته</summary>
    public void PassDeadline(int warningId, int daysAgo) => Change(db => db.SupervisionWarnings.Single(w => w.DocumentId == warningId).Deadline = Day(-daysAgo));
}

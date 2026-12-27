using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Attachments.Commands.Upload;
using Application.Features.EngineeringSupervision.Contracts.Commands.Certify;
using Application.Features.EngineeringSupervision.Contracts.Commands.Sign;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetById;
using Application.Features.EngineeringSupervision.Documents.Commands.Archive;
using Application.Features.EngineeringSupervision.Documents.Commands.Create;
using Application.Features.EngineeringSupervision.Documents.Commands.ReturnToDraft;
using Application.Features.EngineeringSupervision.Projects.Queries.GetById;
using Application.Features.EngineeringSupervision.Quantities.Commands.Create;
using Application.Features.EngineeringSupervision.Visits.Commands.Create;
using Application.Features.EngineeringSupervision.Visits.Commands.SaveResults;
using Domain.Enums.EngineeringSupervision;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>خطوات المتابعة الميدانية: عقد ببنوده جارٍ منذ مدة، ووثيقة وصورتها الموقّعة وأرشفتها، وزيارة ونتائجها، ومحضر حصر</summary>
internal sealed partial class SupervisionWorld
{
    public static DateTime Day(int fromToday) => DateTime.Today.AddDays(fromToday);

    public static SupervisionContractItemFormDto Item(string code, decimal quantity, decimal price, string unit = "م3") =>
        new() { Code = code, Description = $"وصف {code}", Unit = unit, Quantity = quantity, UnitPrice = price };

    // ════════════════════ العقد ════════════════════

    /// <summary>عقد موقّع ومصدّق بانتظار المباشرة؛ قيمته من بنوده إن وُجدت</summary>
    public async Task<SupervisionContractDto> AddCertified(int projectId, int signedOn = -2, params SupervisionContractItemFormDto[] items)
    {
        var contract = await AddContract(projectId, items.Length > 0 ? null : 10_000m, items);
        await As(Head, new SignSupervisionContractCommand(contract.Id, new SupervisionContractSignFormDto { Number = $"ع-{contract.Id}", ContractDate = Day(signedOn) }));
        return await As(Head, new CertifySupervisionContractCommand(contract.Id, new SupervisionContractCertifyFormDto { CertifiedDate = Day(signedOn) }));
    }

    /// <summary>عقد مدته 90 يوماً باشر من أيام، بأمر مباشرة مؤرشف</summary>
    public async Task<SupervisionContractDto> AddRunning(int projectId, int startedDaysAgo = 10, params SupervisionContractItemFormDto[] items)
    {
        var contract = await AddCertified(projectId, -startedDaysAgo - 5, items);
        var order = await AddDocument(DocumentForm(projectId, SupervisionDocumentKind.Commencement, contract.Id, Day(-startedDaysAgo)));
        await Archive(order.Id);
        return await Contract(contract.Id);
    }

    public Task<SupervisionContractDto> Contract(int id, int user = Head) => As(user, new GetSupervisionContractByIdQuery(id));

    public Task<SupervisionProjectDto> Project(int id, int user = Head) => As(user, new GetSupervisionProjectByIdQuery(id));

    // ════════════════════ الوثائق ════════════════════

    public static SupervisionDocumentFormDto DocumentForm(int projectId, SupervisionDocumentKind kind, int? contractId = null, DateTime? effective = null) => new()
    {
        ProjectId = projectId,
        Kind = (int)kind,
        ContractId = contractId,
        Source = (int)SupervisionDocumentSource.ExecutingBranch,
        PaperNumber = "ص-1",
        DocumentDate = effective < DateTime.Today ? effective.Value : DateTime.Today,
        EffectiveDate = effective,
        Summary = "ملخص الورقة"
    };

    public Task<SupervisionDocumentDto> AddDocument(SupervisionDocumentFormDto form, int user = Head) =>
        As(user, new CreateSupervisionDocumentCommand(form));

    /// <summary>صورة الورقة الموقّعة</summary>
    public Task<SupervisionAttachmentDto> Scan(int documentId, int user = Head) =>
        As(user, new UploadSupervisionAttachmentCommand((int)SupervisionEntityType.Document, documentId, (int)SupervisionAttachmentKind.SignedDocument, null,
            new BytesUpload("موقّعة.pdf", Pdf)));

    /// <summary>صورة ميدانية لزيارة، وقد توثّق ملاحظة</summary>
    public Task<SupervisionAttachmentDto> Photo(int documentId, int? findingId = null, int user = Head) =>
        As(user, new UploadSupervisionAttachmentCommand((int)SupervisionEntityType.Document, documentId, (int)SupervisionAttachmentKind.FieldPhoto, null,
            new BytesUpload("صورة.pdf", Pdf), findingId));

    /// <summary>يرفع الصورة الموقّعة إن لم تُرفع ثم يؤرشف</summary>
    public async Task<SupervisionDocumentDto> Archive(int documentId, int user = Head)
    {
        if (!Read(db => db.SupervisionAttachments.Any(a => a.DocumentId == documentId && a.Kind == SupervisionAttachmentKind.SignedDocument))) await Scan(documentId);
        return await As(user, new ArchiveSupervisionDocumentCommand(documentId, null));
    }

    public Task<SupervisionDocumentDto> ToDraft(int documentId, int user = Head) =>
        As(user, new ReturnSupervisionDocumentCommand(documentId, new SupervisionReasonDto { Reason = "خطأ في التاريخ" }));

    // ════════════════════ الزيارات ════════════════════

    public static SupervisionVisitFormDto VisitForm(int contractId, DateTime plannedAt, params int[] staff) => new()
    {
        ContractId = contractId,
        VisitType = (int)SupervisionVisitType.Periodic,
        Source = (int)SupervisionDocumentSource.Administration,
        PlannedAt = plannedAt,
        People = (staff.Length > 0 ? staff : [Head]).Select(id => new SupervisionPersonFormDto { UserId = id }).ToList()
    };

    public Task<SupervisionVisitDto> AddVisit(int contractId, DateTime plannedAt, params int[] staff) =>
        As(Head, new CreateSupervisionVisitCommand(VisitForm(contractId, plannedAt, staff)));

    public static SupervisionVisitFindingFormDto Finding(string text, DateTime? due = null, SupervisionFindingPriority priority = SupervisionFindingPriority.Normal, int? id = null) =>
        new() { Id = id, Description = text, DueDate = due, Priority = (int)priority };

    public static SupervisionVisitFollowUpFormDto Closes(int findingId) =>
        new() { FindingId = findingId, Result = (int)SupervisionFollowUpResult.Closed, Evidence = "تحقق منه المهندس وصُوّر", Treatment = "أُعيد الصب" };

    public static SupervisionVisitFollowUpFormDto Continues(int findingId, DateTime? due = null) =>
        new() { FindingId = findingId, Result = (int)SupervisionFollowUpResult.Continues, DueDate = due, Treatment = "بدأ العمل" };

    public Task<SupervisionVisitDto> Results(int visitId, SupervisionVisitResultsDto results, int user = Head) =>
        As(user, new SaveSupervisionVisitResultsCommand(visitId, results));

    /// <summary>زيارة تمت بنتائجها</summary>
    public async Task<SupervisionVisitDto> Visited(int contractId, DateTime at, SupervisionVisitFindingFormDto[]? findings = null,
        SupervisionVisitFollowUpFormDto[]? followUps = null, decimal? percent = null, DateTime? next = null)
    {
        var visit = await AddVisit(contractId, at);
        return await Results(visit.Document.Id, new SupervisionVisitResultsDto
        {
            VisitedAt = at,
            WorkProgressPercent = percent,
            NextVisitDate = next,
            Findings = findings?.ToList(),
            FollowUps = followUps?.ToList()
        });
    }

    // ════════════════════ الكميات ════════════════════

    public static SupervisionQuantityReportFormDto QuantityForm(int contractId, DateTime from, DateTime to, params (int ItemId, decimal Quantity)[] lines) => new()
    {
        ContractId = contractId,
        Source = (int)SupervisionDocumentSource.ExecutingBranch,
        DocumentDate = to,
        PeriodFrom = from,
        PeriodTo = to,
        Lines = lines.Select(l => new SupervisionQuantityLineFormDto { ContractItemId = l.ItemId, SupervisionQuantity = l.Quantity }).ToList()
    };

    public Task<SupervisionQuantityReportDto> AddQuantities(SupervisionQuantityReportFormDto form, int user = Head) =>
        As(user, new CreateSupervisionQuantityReportCommand(form));

    /// <summary>محضر فترة مؤرشف (كميات الفترة وحدها)</summary>
    public async Task<SupervisionQuantityReportDto> Measured(int contractId, DateTime from, DateTime to, params (int ItemId, decimal Quantity)[] lines)
    {
        var report = await AddQuantities(QuantityForm(contractId, from, to, lines));
        await Archive(report.Document.Id);
        return report;
    }
}

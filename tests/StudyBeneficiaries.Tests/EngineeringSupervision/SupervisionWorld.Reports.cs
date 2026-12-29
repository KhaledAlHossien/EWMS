using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Request.Reports;
using Application.DTOs.Response.EngineeringSupervision;
using Application.DTOs.Response.Reports;
using Application.Features.EngineeringSupervision.Penalties.Commands.Create;
using Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract;
using Application.Features.EngineeringSupervision.Tenders.Commands.Fail;
using Application.Features.Reports.Queries.Preview;
using Domain.Enums.EngineeringSupervision;
using Xunit;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>تقارير الإشراف: تشغيلها بفلاترها، وقراءة أعمدتها بعناوينها، وبيانات تملؤها كلها</summary>
internal sealed partial class SupervisionWorld
{
    // ════════════════════ التشغيل والقراءة ════════════════════

    public static ReportRunRequestDto With(params (string Key, object Value)[] filters) =>
        new() { Filters = filters.ToDictionary(f => f.Key, f => f.Value is DateTime day ? day.ToString("yyyy-MM-dd") : f.Value.ToString()) };

    public async Task<ReportTableDto> Report(string key, int user = Head, params (string Key, object Value)[] filters) =>
        (await As(user, new PreviewReportQuery($"supervision-{key}", With(filters)))).Table;

    public static List<string> Headers(ReportTableDto table) => table.Columns.Select(c => c.Header).ToList();

    public static T Cell<T>(ReportTableDto table, object?[] row, string header) => (T)row[Headers(table).IndexOf(header)]!;

    public static List<T> Values<T>(ReportTableDto table, string header) => table.Rows.Select(r => Cell<T>(table, r, header)).ToList();

    public static object?[] Row(ReportTableDto table, string header, object value) => Assert.Single(table.Rows, r => Equals(Cell<object?>(table, r, header), value));

    public Task<SupervisionPenaltyDto> AddPenalty(int contractId) => As(Head, new CreateSupervisionPenaltyCommand(new SupervisionPenaltyFormDto { ContractId = contractId, DocumentDate = DateTime.Today }));

    /// <summary>عملية أُرسيت ووُقّع عقدها بتأمين نهائي، وأخرى فشلت، وعقد جارٍ متأخر عليه زيارة وملاحظة متأخرة، وطلب متعثر</summary>
    public async Task<(int Project, int Contract, SupervisionTenderDto Tender, SupervisionContractDto Running)> FillForReports()
    {
        await AddOpeningCommittees();
        var project = await Open();
        var (tender, _, reserve) = await Awarded(TenderForm(project.Id));
        Change(db => db.SupervisionTenders.Single(t => t.Id == tender.Id).SecretValue = 9_600);
        await InitialGuarantee(reserve.Id, 200);
        await Notice(tender.Id);
        var contract = await As(Head, new CreateSupervisionTenderContractCommand(tender.Id, new SupervisionStepDto()));
        await Sign(contract.Id);
        await AddGuarantee(contract.Id, 450, Day(10));
        var failed = await Announce(TenderForm(project.Id, SupervisionTenderPath.Direct));
        await As(Head, new FailSupervisionTenderCommand(failed.Id, new SupervisionTenderCloseDto { Reason = "لم يتقدم أحد" }));
        var running = await AddRunning(project.Id, 100, Item("A", 10, 1_000));
        await Visited(running.Id, Day(-4).AddHours(9), [Finding("تشقق", Day(-1)), Finding("تنظيف")], percent: 40);
        var stalled = await AddTender(TenderForm(project.Id));
        Change(db => db.SupervisionTenders.Single(t => t.Id == stalled.Id).StatusSince = Day(-15));
        return (project.Id, contract.Id, tender, running);
    }
}

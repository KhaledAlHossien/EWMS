using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Indicators;
using Application.Features.Reports.Queries.GetDefinition;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>صحة ما في كل تقرير من تقارير الإشراف</summary>
public sealed class SupervisionReportTests : IDisposable
{
    private const int Clerk = 95;

    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    // ════════════════════ التعاقد ════════════════════

    [Fact]
    public async Task The_tenders_report_hides_the_estimate_and_the_secret_value()
    {
        var (_, contract, tender, _) = await _w.FillForReports();
        var table = await _w.Report("tenders");
        var row = Row(table, "رقم العملية", tender.Number);
        Assert.Equal(("شركة النور", 9_000m, 2, 10_000m, 9_600m), (Cell<string>(table, row, "الفائز"), Cell<decimal?>(table, row, "قيمة الترسية"), Cell<int>(table, row, "العروض المستلمة"),
            Cell<decimal?>(table, row, "الكلفة التقديرية"), Cell<decimal?>(table, row, "السعر السري")));
        Assert.Equal($"ع-{contract}", Cell<string>(table, row, "رقم العقد"));
        var failed = Row(table, "سبب الفشل أو الإلغاء", SupervisionRules.Name(SupervisionTenderClosingCause.NoBids));
        Assert.Equal(("لم يتقدم أحد", null), (Cell<string>(table, failed, "تفصيل السبب"), Cell<string?>(table, failed, "الفائز")));

        _w.AddUser(Clerk, Branch, "بلا أسعار", "ExportSupervisionTendersReport", SupervisionPermissions.ViewTenderSecretValue);
        var limited = Headers(await _w.Report("tenders", Clerk));
        Assert.DoesNotContain("الكلفة التقديرية", limited);
        Assert.Contains("السعر السري", limited);
        Assert.Equal(1, (await _w.Report("tenders", Head, ("path", (int)SupervisionTenderPath.Direct))).Total);
        Assert.Equal(0, (await _w.Report("tenders", Head, ("from", Day(1)))).Total);
    }

    [Fact]
    public async Task The_bids_report_shows_scores_prices_and_results()
    {
        var (_, _, tender, _) = await _w.FillForReports();
        var table = await _w.Report("bids");
        var row = Row(table, "المتقدم", "شركة النور");
        Assert.Equal((tender.Number, 1, 9_000m, SupervisionRules.Name(SupervisionBidStatus.Awarded)),
            (Cell<string>(table, row, "رقم العملية"), Cell<int>(table, row, "رقم العرض"), Cell<decimal?>(table, row, "السعر"), Cell<string>(table, row, "النتيجة")));
        Assert.Equal([1, 2], Values<int>(table, "رقم العرض"));
    }

    [Fact]
    public async Task The_stalled_report_shows_the_late_and_names_who_holds_them()
    {
        var project = await _w.Open();
        var late = await _w.AddTender(TenderForm(project.Id));
        await _w.AddTender(TenderForm(project.Id));
        _w.SetTenderSince(late.Id, 10);
        var table = await _w.Report("stalled");
        var row = Assert.Single(table.Rows);
        Assert.Equal((late.Number, 10, 3, "رئيس الإشراف"), (Cell<string>(table, row, "الرقم"), Cell<int>(table, row, "أيام الانتظار"), Cell<int?>(table, row, "التأخر عن المهلة (يوم)"), Cell<string>(table, row, "عند من")));
        table = await _w.Report("stalled", Head, ("all", 1));
        Assert.Equal([3, null], Values<int?>(table, "التأخر عن المهلة (يوم)"));
        Assert.Empty((await _w.Report("stalled", Head, ("step", (int)SupervisionWaitingStep.Signature))).Rows);

        // لا أحد يملك صلاحية الخطوة: يُكتب ذلك
        _w.Change(db => db.RolePermissions.RemoveRange(db.RolePermissions.Where(p => p.Permission.Name == SupervisionPermissions.ApproveTender && p.RoleId == Head)));
        Assert.StartsWith("لا أحد", Assert.Single(Values<string>(await _w.Report("stalled"), "عند من")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_indicators_report_matches_the_page()
    {
        await _w.FillForReports();
        var table = await _w.Report("indicators", Head, ("from", Day(-40)), ("to", Day(0)));
        Assert.Contains($"{Day(-41):yyyy/MM/dd}", Headers(table)[5], StringComparison.Ordinal);
        var row = Assert.Single(table.Rows, r => Cell<string>(table, r, "المؤشر") == "عمليات أُرسيت");
        Assert.Equal(("الطرح والعروض", "عدد", 1m), (Cell<string>(table, row, "القسم"), Cell<string>(table, row, "الوحدة"), Cell<decimal?>(table, row, "القيمة")));
        // توزع المؤشر أسطر بعده
        Assert.Contains(table.Rows, r => Cell<string>(table, r, "المؤشر") == "عمليات أُعلن عنها" && Cell<string?>(table, r, "البند") == SupervisionRules.Name(SupervisionTenderPath.Direct));

        var message = (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Report("indicators"))).Message;
        Assert.Contains("من تاريخ", message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Report("indicators", Head, ("from", new DateTime(2025, 1, 1)), ("to", new DateTime(2025, 1, 1).AddDays(SupervisionPeriod.MaxDays))));
        _w.AddUser(Clerk, Branch, "بلا أسعار", "ExportSupervisionIndicatorsReport");
        Assert.DoesNotContain(Values<string>(await _w.Report("indicators", Clerk, ("from", Day(-40)), ("to", Day(0))), "المؤشر"), i => i.Contains("التوفير", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_contractors_report_has_no_identity_numbers_and_shows_ratings_by_permission()
    {
        await _w.FillForReports();
        _w.Change(db =>
        {
            var winner = db.SupervisionContractors.Single(c => c.Name == "شركة النور");
            (winner.NationalId, winner.Phone, winner.Specialty) = ("010101", "0999999999", "طرق وجسور");
        });
        var table = await _w.Report("contractors");
        Assert.DoesNotContain(table.Rows, r => r.Any(v => v is "010101" or "0999999999"));
        var row = Row(table, "الاسم", "شركة النور");
        Assert.Equal((1, 1, 1, 1, 9_000m, null), (Cell<int>(table, row, "العروض"), Cell<int>(table, row, "العروض الفائزة"), Cell<int>(table, row, "العقود الموقّعة"), Cell<int>(table, row, "القائمة منها"),
            Cell<decimal?>(table, row, "قيمة العقود (دولار)"), Cell<decimal?>(table, row, "قيمة العقود (ل.س)")));
        Assert.Equal("شركة النور", Assert.Single(Values<string>(await _w.Report("contractors", Head, ("specialty", "جسور")), "الاسم")));
        Assert.Equal(2, (await _w.Report("contractors", Head, ("contracted", 1))).Total);

        _w.AddUser(Clerk, Branch, "بلا تقييم", "ExportSupervisionContractorsReport");
        var limited = Headers(await _w.Report("contractors", Clerk));
        Assert.DoesNotContain(limited, h => h.StartsWith("الغرامات", StringComparison.Ordinal) || h is "متوسط التقييم %" or "التصنيف" or "آخر توصية");
    }

    [Fact]
    public async Task The_guarantees_report_joins_contracts_and_bids()
    {
        var (_, _, tender, _) = await _w.FillForReports();
        var table = await _w.Report("guarantees");
        Assert.Equal((2, 2), (table.Total, table.Rows.Count));
        var final = Row(table, "المبلغ (دولار)", 450m);
        Assert.Equal((10, null), (Cell<int?>(table, final, "الأيام الباقية"), Cell<string?>(table, final, "الموقف")));
        // تأمين الاحتياط بعد توقيع عقد الفائز
        var initial = Row(table, "المبلغ (دولار)", 200m);
        Assert.Equal((tender.Number, "شركة الأمل", "انتهت الحاجة إليه"), (Cell<string>(table, initial, "العقد أو العملية"), Cell<string>(table, initial, "المقاول"), Cell<string?>(table, initial, "الموقف")));
        Assert.Equal([200m], Values<decimal?>(await _w.Report("guarantees", Head, ("releasable", 1)), "المبلغ (دولار)"));
        Assert.Equal([450m], Values<decimal?>(await _w.Report("guarantees", Head, ("days", 10)), "المبلغ (دولار)"));
        Assert.Empty((await _w.Report("guarantees", Head, ("days", 9))).Rows);
    }

    // ════════════════════ التنفيذ ════════════════════

    [Fact]
    public async Task The_contracts_and_projects_reports_match_their_pages()
    {
        var (project, contract, _, running) = await _w.FillForReports();
        var table = await _w.Report("contracts");
        var row = Row(table, "رقم العقد", $"ع-{running.Id}");
        Assert.Equal((10_000m, null, Day(-10), 10, 40m, "مقدّر", 2), (Cell<decimal?>(table, row, "القيمة الأصلية (دولار)"), Cell<decimal?>(table, row, "القيمة الأصلية (ل.س)"), Cell<DateTime?>(table, row, "الإنجاز التعاقدي"),
            Cell<int?>(table, row, "التأخر (يوم)"), Cell<decimal?>(table, row, "الإنجاز %"), Cell<string?>(table, row, "مصدر الإنجاز"), Cell<int?>(table, row, "ملاحظات مفتوحة")));
        Assert.Equal([$"ع-{running.Id}"], Values<string>(await _w.Report("contracts", Head, ("late", 1)), "رقم العقد"));
        Assert.Equal([$"ع-{contract}"], Values<string>(await _w.Report("contracts", Head, ("status", (int)SupervisionContractStatus.AwaitingCertification)), "رقم العقد"));

        table = await _w.Report("projects");
        row = Assert.Single(table.Rows);
        Assert.Equal((2, 19_000m, 1, 10), (Cell<int>(table, row, "العقود الموقّعة"), Cell<decimal?>(table, row, "قيمة العقود (دولار)"), Cell<int?>(table, row, "عقود متأخرة"), Cell<int?>(table, row, "أطول تأخر (يوم)")));
        Assert.Equal((await _w.Project(project)).FollowUp!.ProgressPercent, Cell<decimal?>(table, row, "الإنجاز %"));

        // مصادر الإنجاز بصلاحيات عرضها
        _w.AddUser(Clerk, Branch, "بلا زيارات", "ExportSupervisionContractsReport");
        table = await _w.Report("contracts", Clerk);
        row = Row(table, "رقم العقد", $"ع-{running.Id}");
        Assert.Equal((null, null, 10), (Cell<decimal?>(table, row, "الإنجاز %"), Cell<int?>(table, row, "ملاحظات مفتوحة"), Cell<int?>(table, row, "التأخر (يوم)")));
    }

    [Fact]
    public async Task The_changes_report_sums_only_what_was_approved()
    {
        _w.AddSigners();
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 30, Item("1", 100, 10));
        var form = ChangeForm(contract.Id, Line(contract.Items[0].Id, 20));
        form.ExtensionDays = 15;
        var order = await _w.Changed(form);
        var annex = await _w.AddAnnex(order.Document.Id);
        var draft = await _w.AddChange(ChangeForm(contract.Id, Line(contract.Items[0].Id, 2)));
        var table = await _w.Report("changes");
        var row = Row(table, "رقم الأمر", order.Document.Number);
        Assert.Equal((200m, null, 1_200m, 15, 20m, annex.Document.Number), (Cell<decimal?>(table, row, "التغيير (دولار)"), Cell<decimal?>(table, row, "التغيير (ل.س)"), Cell<decimal?>(table, row, "القيمة بعده"),
            Cell<int?>(table, row, "التمديد (يوم)"), Cell<decimal?>(table, row, "الزيادات من الأصل %"), Cell<string?>(table, row, "الملحق")));
        var waiting = Row(table, "رقم الأمر", draft.Document.Number);
        Assert.Equal((null, null, true), (Cell<decimal?>(table, waiting, "التغيير (دولار)"), Cell<decimal?>(table, waiting, "القيمة بعده"),
            Cell<string>(table, waiting, "أثر لم يُعتمد بعد").Contains("20", StringComparison.Ordinal)));
        Assert.Equal(1, (await _w.Report("changes", Head, ("status", (int)SupervisionDocumentStatus.Archived))).Total);
        // وتقرير العقود يعرض الأصل وأثر الأوامر
        table = await _w.Report("contracts");
        row = Assert.Single(table.Rows);
        Assert.Equal((1_000m, 200m, 15, Day(-30 + 105)), (Cell<decimal?>(table, row, "القيمة الأصلية (دولار)"), Cell<decimal?>(table, row, "أوامر التغيير (دولار)"),
            Cell<int?>(table, row, "التمديد (يوم)"), Cell<DateTime?>(table, row, "الإنجاز التعاقدي")));
    }

    [Fact]
    public async Task The_warnings_report_and_the_contractors_report_count_the_letters()
    {
        _w.AddSigners();
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id);
        var warning = await _w.Warned(WarningForm(contract.Id));
        await _w.AddWarning(WarningForm(contract.Id, SupervisionWarningReason.Documents));
        _w.PassDeadline(warning.Document.Id, 1);
        var table = await _w.Report("warnings");
        Assert.Equal(2, table.Total);
        var row = Row(table, "رقم الإنذار", warning.Document.Number);
        Assert.Equal((warning.ReasonName, "ضاعف ورش العمل", Day(-1), "نعم"), (Cell<string>(table, row, "المخالفة"), Cell<string>(table, row, "المطلوب من المقاول"), Cell<DateTime>(table, row, "المهلة حتى"), Cell<string?>(table, row, "انتهت المهلة")));
        table = await _w.Report("contractors");
        Assert.Equal([1], Values<int>(table, "الإنذارات"));
        _w.AddUser(Clerk, Branch, "بلا إنذارات", "ExportSupervisionContractorsReport");
        Assert.DoesNotContain("الإنذارات", Headers(await _w.Report("contractors", Clerk)));
    }

    [Fact]
    public async Task The_penalties_report_estimates_what_has_no_letter_as_the_letter_would()
    {
        _w.AddSigners();
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, startedDaysAgo: 110, endedDaysAgo: 5);   // تأخر 15 يوماً
        await _w.AddEnded(project.Id);   // بلا تأخير
        var table = await _w.Report("penalties");
        var row = Assert.Single(table.Rows);
        var (days, percent, estimate) = (Cell<int>(table, row, "أيام التأخير"), Cell<decimal>(table, row, "النسبة المطبقة %"), Cell<decimal?>(table, row, "غير نهائية: مقدّرة أو بكتاب لم يُؤرشف"));
        Assert.Equal(("لم يُكتب", 15), (Cell<string>(table, row, "الكتاب"), days));
        Assert.True(estimate > 0);
        // فترة الكتاب لا تنطبق على ما لا كتاب له
        Assert.Empty((await _w.Report("penalties", Head, ("from", Day(-5)))).Rows);
        Assert.Single((await _w.Report("penalties", Head, ("kind", 2), ("to", Day(0)))).Rows);

        var letter = await _w.AddPenalty(contract.Id);
        table = await _w.Report("penalties");
        row = Assert.Single(table.Rows);
        Assert.Equal((letter.Document.Number, days, percent, estimate), (Cell<string>(table, row, "رقم الكتاب"), Cell<int>(table, row, "أيام التأخير"), Cell<decimal>(table, row, "النسبة المطبقة %"),
            Cell<decimal?>(table, row, "غير نهائية: مقدّرة أو بكتاب لم يُؤرشف")));
        Assert.Empty((await _w.Report("penalties", Head, ("kind", 2))).Rows);
        // المؤرشف وحده يُجمع
        Assert.Null(Cell<decimal?>(table, row, "الغرامة (دولار)"));
        await _w.Approve(letter.Document.Id);
        table = await _w.Report("penalties", Head, ("kind", 1));
        Assert.Equal((estimate, null), (Cell<decimal?>(table, Assert.Single(table.Rows), "الغرامة (دولار)"), Cell<decimal?>(table, table.Rows[0], "غير نهائية: مقدّرة أو بكتاب لم يُؤرشف")));
    }

    [Fact]
    public async Task The_visits_and_findings_reports_follow_a_finding_from_opening_to_closing()
    {
        var (_, _, _, running) = await _w.FillForReports();
        var planned = await _w.AddVisit(running.Id, DateTime.Now.AddDays(2), Head, Follower);
        var table = await _w.Report("visits", Head, ("to", Day(5)));
        var row = Row(table, "الرقم", planned.Document.Number);
        Assert.Equal((SupervisionRules.Name(SupervisionVisitState.Planned), "رئيس الإشراف، المتابع", 0), (Cell<string>(table, row, "الحالة"), Cell<string>(table, row, "فريق الزيارة"), Cell<int>(table, row, "ملاحظات فُتحت")));
        row = Row(table, "الإنجاز المقدّر %", 40m);
        Assert.Equal((2, 0, SupervisionRules.Name(SupervisionVisitState.AwaitingArchive)), (Cell<int>(table, row, "ملاحظات فُتحت"), Cell<int>(table, row, "ملاحظات أُغلقت"), Cell<string>(table, row, "الحالة")));

        table = await _w.Report("findings");
        row = Row(table, "الملاحظة", "تشقق");
        Assert.Equal((1, null), (Cell<int?>(table, row, "التأخر (يوم)"), Cell<DateTime?>(table, row, "أُغلقت في")));
        Assert.Equal(["تشقق"], Values<string>(await _w.Report("findings", Head, ("overdue", 1)), "الملاحظة"));

        var id = _w.Read(db => db.SupervisionFindings.Single(f => f.Description == "تشقق").Id);
        await _w.Visited(running.Id, Day(-1).AddHours(9), followUps: [Closes(id)]);
        table = await _w.Report("findings", Head, ("status", (int)SupervisionFindingStatus.Closed));
        row = Assert.Single(table.Rows);
        Assert.Equal((Day(-1), 3, 1, null), (Cell<DateTime?>(table, row, "أُغلقت في"), Cell<int>(table, row, "عمرها أو مدة إغلاقها (يوم)"), Cell<int>(table, row, "مرات المتابعة"), Cell<int?>(table, row, "التأخر (يوم)")));
        Assert.Equal(1, Values<int>(await _w.Report("visits", Head, ("to", Day(5))), "ملاحظات أُغلقت").Sum());
    }

    [Fact]
    public async Task The_documents_report_has_only_the_kinds_the_user_may_see()
    {
        await _w.FillForReports();
        var all = await _w.Report("documents");
        Assert.Contains(SupervisionRules.Name(SupervisionDocumentKind.TenderAward), Values<string>(all, "النوع"));
        Assert.Contains("2 من 2", Values<string?>(all, "التواقيع").Select(s => s ?? "—").Select(s => s.StartsWith('2') ? "2 من 2" : s));

        _w.AddUser(Clerk, Branch, "زيارات", "ExportSupervisionDocumentsReport", SupervisionPermissions.ViewVisits);
        var visits = await _w.Report("documents", Clerk);
        Assert.Equal([SupervisionRules.Name(SupervisionDocumentKind.FieldVisit)], Values<string>(visits, "النوع").Distinct());
        // نوع لا يراه ليس من خياراته، فلا يُطلب
        var kinds = (await _w.As(Clerk, new GetReportDefinitionQuery("supervision-documents"))).Filters.Single(f => f.Key == "kind");
        Assert.Equal(((int)SupervisionDocumentKind.FieldVisit).ToString(), Assert.Single(kinds.Options).Value);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Report("documents", Clerk, ("kind", (int)SupervisionDocumentKind.TenderAward)));
    }
}

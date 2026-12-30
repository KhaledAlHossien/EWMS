using System.Text;
using Application.Common;
using Application.DTOs.Response.Reports;
using Application.Features.Reports.Queries.Export;
using Application.Features.Reports.Queries.GetCatalog;
using Application.Features.Reports.Queries.GetDefinition;
using Application.Features.Reports.Queries.Preview;
using Application.Features.Reports.Queries.Print;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>تقارير الإشراف في مركز التقارير: صلاحية كل تقرير وحدّه وفلاتره وتنزيله</summary>
public sealed class SupervisionReportAccessTests : IClassFixture<FilledReports>
{
    private static readonly string[] Keys =
    [
        "supervision-indicators", "supervision-stalled", "supervision-tenders", "supervision-bids", "supervision-contractors", "supervision-guarantees",
        "supervision-projects", "supervision-contracts", "supervision-changes", "supervision-penalties", "supervision-warnings", "supervision-visits", "supervision-findings", "supervision-documents"
    ];

    public static TheoryData<string> AllReports => new(Keys);

    private readonly SupervisionWorld _w;

    public SupervisionReportAccessTests(FilledReports filled) => _w = filled.World;

    [Fact]
    public async Task Every_report_has_its_own_permission_and_appears_for_its_holder_only()
    {
        var catalog = (await _w.As(Head, new GetReportCatalogQuery())).Where(r => r.Group == "الإشراف الهندسي").Select(r => r.Key);
        Assert.Equal(Keys, catalog);
        Assert.Empty(await _w.As(Follower, new GetReportCatalogQuery()));   // صلاحيات العرض وحدها

        var exports = AllSupervision.Where(p => p.StartsWith("Export", StringComparison.Ordinal) && p.EndsWith("Report", StringComparison.Ordinal)).ToArray();
        Assert.Equal(Keys.Length, exports.Length);
        Assert.All(exports, p => Assert.Contains(p, AppPermissions.AnyOf["AnyReportExport"]));
        for (var i = 0; i < exports.Length; i++) _w.AddUser(200 + i, Branch, $"موظف {i}", exports[i]);
        var seen = new List<string>();
        for (var i = 0; i < exports.Length; i++) seen.Add(Assert.Single(await _w.As(200 + i, new GetReportCatalogQuery())).Key);
        Assert.Equal(Keys.Order(), seen.Order());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(200, new GetReportDefinitionQuery(Keys.First(k => k != seen[0]))));
    }

    [Theory, MemberData(nameof(AllReports))]
    public async Task A_report_runs_with_every_filter(string key)
    {
        foreach (var user in new[] { Head, Organization })
        {
            var definition = await _w.As(user, new GetReportDefinitionQuery(key));
            Assert.Equal(user == Organization, definition.Filters.Any(f => f.Key == "branch"));
            var plain = await Table(key, user);
            Assert.NotEmpty(plain.Rows);
            Assert.All(plain.Rows, r => Assert.Equal(plain.Columns.Count, r.Length));
            Assert.Equal(Headers(plain).Count, Headers(plain).Distinct().Count());
            // ما يُطبع يتسع في عرض الورقة
            Assert.InRange(plain.Columns.Count(c => c.Print), 5, 17);

            foreach (var filter in definition.Filters.Where(f => f.Key is not ("from" or "to")))
                foreach (var value in filter.Type switch
                {
                    ReportFilterType.Select => filter.Options.Select(o => o.Value).Take(3).Append(filter.Options.LastOrDefault()?.Value).OfType<string>().Distinct(),
                    ReportFilterType.Number => ["30"],
                    _ => ["طريق"]
                })
                {
                    var table = await Table(key, user, (filter.Key, value));
                    Assert.True(table.Total <= plain.Total || filter.Key == "all" || key == "supervision-indicators", $"{filter.Key}={value}");
                }
            await _w.As(user, new PreviewReportQuery(key, With(("from", Day(-60)), ("to", Day(1)))));
        }
    }

    [Theory, MemberData(nameof(AllReports))]
    public async Task A_report_stays_within_the_branch(string key)
    {
        // فرع آخر: لا سجل من هذا الفرع، ولا خيار فلتر منه
        var other = await Table(key, Stranger);
        if (key == "supervision-contractors") Assert.All(Values<int>(other, "العقود الموقّعة"), n => Assert.Equal(0, n));   // سجل مشترك بأرقام فرعه
        else if (key != "supervision-indicators") Assert.Empty(other.Rows);
        var filters = (await _w.As(Stranger, new GetReportDefinitionQuery(key))).Filters;
        Assert.All(filters.Where(f => f.Key is "project" or "contractor" or "party" or "executing"),
            f => Assert.DoesNotContain(f.Options, o => o.Label.Contains("طريق") || o.Label.Contains("شركة") || o.Label.Contains("دمشق") || o.Label.Contains("الإشراف")));

        if (key is not ("supervision-contractors" or "supervision-indicators")) Assert.Empty((await Table(key, FilledReports.Unplaced)).Rows);
    }

    [Theory, MemberData(nameof(AllReports))]
    public async Task A_report_is_exported_printed_and_logged(string key)
    {
        var file = await _w.As(Head, new ExportReportQuery(key, With(Required(key))));
        Assert.Equal("PK", Encoding.ASCII.GetString(file.Content, 0, 2));
        var print = await _w.As(Head, new PrintReportQuery(key, With(Required(key))));
        Assert.All(print.Table.Rows, r => Assert.Equal(print.Table.Columns.Count, r.Length));
        Assert.Equal(2, _w.Read(db => db.ReportExportLogs.Count(l => l.ReportKey == key && l.UserId == Head)));
    }

    private async Task<ReportTableDto> Table(string key, int user, params (string, object)[] filters) =>
        (await _w.As(user, new PreviewReportQuery(key, With([.. Required(key), .. filters])))).Table;

    /// <summary>المؤشرات وحدها فترتها مطلوبة</summary>
    private static (string, object)[] Required(string key) => key == "supervision-indicators" ? [("from", Day(-60)), ("to", Day(0))] : [];
}

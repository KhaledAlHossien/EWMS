using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Quantities;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Xunit;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>حساب المنفَّذ من بنود العقد: ترتيب المحاضر، والتراكمي منها، والنسبة والقيمة</summary>
public sealed class SupervisionQuantityRulesTests
{
    private static readonly DateTime Start = new(2026, 1, 1);
    private static readonly SupervisionContractItemDto[] Items =
    [
        new() { Id = 1, Code = "1", Quantity = 100, UnitPrice = 10 },   // 1000
        new() { Id = 2, Code = "2", Quantity = 50, UnitPrice = 60 }     // 3000
    ];

    private static SupervisionQuantityReport Report(int id, int toDay, bool cumulative, params (int Item, decimal? Supervision, decimal? Execution)[] lines) => new()
    {
        DocumentId = id,
        PeriodFrom = Start,
        PeriodTo = Start.AddDays(toDay),
        IsCumulative = cumulative,
        Lines = lines.Select(l => new SupervisionQuantityLine { ContractItemId = l.Item, SupervisionQuantity = l.Supervision, ExecutionQuantity = l.Execution }).ToList()
    };

    private static IEnumerable<SupervisionMeasuredRow> Rows(params SupervisionQuantityReport[] reports) =>
        reports.SelectMany(r => r.Lines.Select(l => new SupervisionMeasuredRow(r.DocumentId, r.PeriodTo, r.IsCumulative, l.ContractItemId, l.ExecutionQuantity,
            l.SupervisionQuantity, l.SurveyQuantity)));

    [Fact]
    public void The_survey_team_measurement_counts_then_the_supervision_then_the_execution_team()
    {
        Assert.Equal(3, SupervisionQuantityRules.Measured(8, 5, 3));
        Assert.Equal(5, SupervisionQuantityRules.Measured(8, 5, null));
        Assert.Equal(8, SupervisionQuantityRules.Measured(8, null, null));
        Assert.Equal(0, SupervisionQuantityRules.Measured(8, 0, null));   // قيس ولم يُنفَّذ منه شيء
        Assert.Null(SupervisionQuantityRules.Measured(null, null, null));
    }

    [Fact]
    public void Period_reports_add_up_and_a_cumulative_one_sets_the_total()
    {
        SupervisionQuantityReport[] reports =
        [
            Report(9, 60, true, (1, 45, null)),             // تراكمي: ما قبله 40 فصار 45
            Report(3, 30, false, (1, 25, null), (2, null, 10)),
            Report(5, 31, false, (1, 15, 99)),
            Report(8, 90, false, (1, 5, null), (2, null, null))
        ];
        var totals = SupervisionQuantityRules.Totals(Rows(reports));
        Assert.Equal((50m, 10m), (totals[1], totals[2]));

        // ما قبل محضر: ترتيبها بنهاية الفترة ثم بالرقم، والمحضر نفسه لا يُحسب
        Assert.Equal(40, SupervisionQuantityRules.Totals(Rows(reports), (Start.AddDays(60), 9))[1]);
        Assert.Equal(25, SupervisionQuantityRules.Totals(Rows(reports), (Start.AddDays(31), 5))[1]);
        Assert.Equal(40, SupervisionQuantityRules.Totals(Rows(reports), (Start.AddDays(31), 6))[1]);
        // وحتى محضر، وهو منه
        Assert.Equal(40, SupervisionQuantityRules.TotalsThrough(Rows(reports), Start.AddDays(31), 5)[1]);
        Assert.Equal(45, SupervisionQuantityRules.TotalsThrough(Rows(reports), Start.AddDays(60), 9)[1]);
        Assert.Empty(SupervisionQuantityRules.Totals(Rows(reports), (Start.AddDays(30), 3)));
    }

    [Fact]
    public void An_overrun_raises_the_value_but_not_the_percent()
    {
        var (percent, value) = SupervisionQuantityRules.Progress(new Dictionary<int, decimal> { [1] = 150, [2] = 10 }, Items);
        Assert.Equal((40m, 2100m), (percent!.Value, value!.Value));   // 100×10 + 10×60 من 4000، والقيمة 150×10 + 600
        Assert.Equal((100m, 4000m), Values(SupervisionQuantityRules.Progress(new Dictionary<int, decimal> { [1] = 100, [2] = 50 }, Items)));
        Assert.Equal((0m, 0m), Values(SupervisionQuantityRules.Progress(new Dictionary<int, decimal> { [1] = 0 }, Items)));
        Assert.Equal((null, null), SupervisionQuantityRules.Progress(new Dictionary<int, decimal>(), Items));
        Assert.Equal((null, null), SupervisionQuantityRules.Progress(new Dictionary<int, decimal> { [1] = 5 }, [new() { Id = 1, Quantity = 9, UnitPrice = 0 }]));
        static (decimal, decimal) Values((decimal? Percent, decimal? Value) p) => (p.Percent!.Value, p.Value!.Value);
    }

    [Fact]
    public void Every_report_keeps_its_running_total()
    {
        var first = Report(3, 30, false, (1, 40, null));
        var contractorOnly = Report(4, 45, false);
        contractorOnly.Lines.Add(new SupervisionQuantityLine { ContractItemId = 1, ContractorQuantity = 90 });
        var second = Report(5, 60, false, (1, 10, null), (2, 25, null));
        SupervisionQuantityRules.Recalculate([second, contractorOnly, first], Items);
        Assert.Equal((10m, 400m), (first.MeasuredPercent, first.ExecutedValue));
        Assert.Equal((null, null), (contractorOnly.MeasuredPercent, contractorOnly.ExecutedValue));   // لا قياس له
        Assert.Equal((50m, 2000m), (second.MeasuredPercent, second.ExecutedValue));
        Assert.Equal(50, SupervisionQuantityRules.Consumed([first, contractorOnly, second], Items));

        // التجاوز يُحسب في المستهلك (لأمر الزيادة) وإن لم يرفع نسبة الإنجاز
        second.Lines[0].SupervisionQuantity = 160;
        SupervisionQuantityRules.Recalculate([first, second], Items);
        Assert.Equal((62.5m, 3500m), (second.MeasuredPercent, second.ExecutedValue));
        Assert.Equal(87.5m, SupervisionQuantityRules.Consumed([first, second], Items));

        // عقد بقيمة إجمالية بلا بنود: النسبة المكتوبة في آخر محضر
        var written = Report(8, 80, false);
        written.ProgressPercent = 81;
        Assert.Equal(81, SupervisionQuantityRules.Consumed([Report(7, 70, false), written], []));
        Assert.Null(SupervisionQuantityRules.Consumed([], []));
        first.Lines[0].SupervisionQuantity = 999_999_999m;
        Assert.Contains("أكبر من الحد المسموح", Assert.Throws<InvalidOperationException>(() =>
            SupervisionQuantityRules.Recalculate([first], [new() { Id = 1, Quantity = 1, UnitPrice = 999_999_999_999m }])).Message, StringComparison.Ordinal);
    }
}

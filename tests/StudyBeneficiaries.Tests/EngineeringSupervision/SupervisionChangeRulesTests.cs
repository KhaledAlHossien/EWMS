using Application.Features.EngineeringSupervision.Changes;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Xunit;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>حساب أمر التغيير: الحد للزيادات وحدها وللنواقص وحدها من القيمة الأصلية، وما يمنع الأمر</summary>
public sealed class SupervisionChangeRulesTests
{
    /// <summary>عقد قيمته 10000 وحدّه 25%: مئة وحدة بـ 60، ومئة بـ 40</summary>
    private static SupervisionContract Contract(params SupervisionContractItem[] items) => new()
    {
        Value = 10_000, DurationDays = 90, ChangeLimitPercent = 25, Status = SupervisionContractStatus.Running,
        Items = items.Length > 0 ? [.. items] : [ItemOf(1, 100, 60), ItemOf(2, 100, 40)]
    };

    private static SupervisionContract LumpSum(decimal increases = 0, decimal decreases = 0) => new()
    {
        Value = 10_000, DurationDays = 90, ChangeLimitPercent = 25, Status = SupervisionContractStatus.Running,
        ChangeIncreases = increases, ChangeDecreases = decreases, ChangesValue = increases - decreases
    };

    private static SupervisionContractItem ItemOf(int id, decimal quantity, decimal price, decimal change = 0) =>
        new() { Id = id, Code = $"{id}", Quantity = quantity, UnitPrice = price, QuantityChange = change };

    private static SupervisionContractChange Order(SupervisionContract contract, params (int Item, decimal Quantity)[] lines)
    {
        var change = new SupervisionContractChange
        {
            Lines = lines.Select(l => new SupervisionContractChangeLine { ContractItemId = l.Item, ContractItem = contract.Items.Single(i => i.Id == l.Item), QuantityChange = l.Quantity }).ToList()
        };
        SupervisionChangeRules.Measure(change, contract);
        return change;
    }

    private static SupervisionContractChange Lump(SupervisionContract contract, decimal amount)
    {
        var change = new SupervisionContractChange { ValueChange = amount };
        SupervisionChangeRules.Measure(change, contract);
        return change;
    }

    [Fact]
    public void A_big_decrease_does_not_hide_a_big_increase()
    {
        var contract = Contract();
        var change = Order(contract, (1, 50), (2, -75));   // +3000 و −3000: صافي القيمة صفر
        Assert.Equal((0m, 3_000m, 3_000m), (change.ValueChange, change.IncreasesAfter, change.DecreasesAfter));
        var problem = SupervisionChangeRules.LimitProblem(change, contract);
        Assert.Equal("زيادات العقد مع هذا الأمر 3,000 (30%) أكبر من حد أوامر التغيير 25% (2,500) — خفّضها، أو اكتب القرار الاستثنائي وتعليله", problem);
        Assert.StartsWith("نواقص العقد", SupervisionChangeRules.LimitProblem(Order(contract, (1, 10), (2, -75)), contract), StringComparison.Ordinal);
    }

    [Fact]
    public void The_limit_itself_is_allowed_and_one_more_is_not()
    {
        var contract = LumpSum();
        Assert.Null(SupervisionChangeRules.LimitProblem(Lump(contract, 2_500), contract));
        Assert.NotNull(SupervisionChangeRules.LimitProblem(Lump(contract, 2_500.01m), contract));
        Assert.Null(SupervisionChangeRules.LimitProblem(Lump(contract, -2_500), contract));
        Assert.NotNull(SupervisionChangeRules.LimitProblem(Lump(contract, -2_500.01m), contract));
        // القرار الاستثنائي المعلل
        var over = Lump(contract, 4_000);
        over.ExceptionalDecision = "قرار 15 في 2026/12/01";
        Assert.Null(SupervisionChangeRules.LimitProblem(over, contract));
        // وتمديد لا يزيد شيئاً لا يمنعه تجاوز سابق
        var extension = new SupervisionContractChange { ExtensionDays = 10 };
        SupervisionChangeRules.Measure(extension, LumpSum(4_000));
        Assert.Null(SupervisionChangeRules.LimitProblem(extension, LumpSum(4_000)));
    }

    [Fact]
    public void Orders_accumulate_from_the_original_value_and_an_item_counts_by_its_net()
    {
        // بند زاد 30 في أمر سابق: إنقاصه 20 يُبقي زيادته 10 وحدها
        var contract = Contract(ItemOf(1, 100, 60, 30), ItemOf(2, 100, 40));
        contract.ChangesValue = 1_800;
        var change = Order(contract, (1, -20));
        Assert.Equal((11_800m, -1_200m, 600m, 0m, 130m), (change.ValueBefore, change.ValueChange, change.IncreasesAfter, change.DecreasesAfter, change.Lines[0].QuantityBefore));
        // وزيادته 15 تبلغ 45 وحدة = 2700 من القيمة الأصلية لا من المعدَّلة
        Assert.Contains("2,700 (27%)", SupervisionChangeRules.LimitProblem(Order(contract, (1, 15)), contract), StringComparison.Ordinal);
        // وعقد بلا بنود تُجمع زياداته ونواقصه بلا صافٍ
        var lump = LumpSum(1_000, 500);
        Assert.Equal((10_500m, 1_000m, 2_500m), Lump(lump, -2_000) is var c ? (c.ValueBefore, c.IncreasesAfter, c.DecreasesAfter) : default);
    }

    [Fact]
    public void The_changes_always_add_up_to_the_value_of_the_items()
    {
        // كسور تُقرَّب: فرق قيمة البند قبله وبعده، لا قيمة الفرق وحده
        var contract = Contract(ItemOf(1, 10.333m, 3.33m));
        var change = Order(contract, (1, 1.111m));
        Assert.Equal(SupervisionLineTotal(11.444m, 3.33m) - SupervisionLineTotal(10.333m, 3.33m), change.ValueChange);
        static decimal SupervisionLineTotal(decimal quantity, decimal price) => Math.Round(quantity * price, 2, MidpointRounding.AwayFromZero);
    }

    [Fact]
    public void What_a_contract_does_not_accept_is_named()
    {
        var contract = Contract();
        string? Problem(SupervisionContractChange change, SupervisionContract? on = null) => SupervisionChangeRules.FormProblem(change, on ?? contract);
        Assert.Equal("الأمر بلا أثر — أضف بنداً أو تمديداً أو أياماً مبررة", Problem(Order(contract)));
        Assert.Contains("البند «1»: النقص أكبر من كميته الآن (100)", Problem(Order(contract, (1, -101))), StringComparison.Ordinal);
        Assert.Null(Problem(Order(contract, (1, -100))));

        SupervisionContractChange Days(int extension, int justified = 0)
        {
            var change = new SupervisionContractChange { ExtensionDays = extension, JustifiedDays = justified };
            SupervisionChangeRules.Measure(change, contract);
            return change;
        }
        Assert.Contains("التقصير لا يُبقي", Problem(Days(-90)), StringComparison.Ordinal);
        Assert.Null(Problem(Days(-89)));
        Assert.Null(Problem(Days(0, 5)));
        Assert.Contains("النقص أكبر من قيمة العقد الآن (10,000)", Problem(Lump(LumpSum(), -10_000.01m), LumpSum()), StringComparison.Ordinal);

        // المفسوخ: أيام مبررة وحدها
        contract.Status = SupervisionContractStatus.Terminated;
        Assert.Contains("أيام مبررة وحدها", Problem(Days(5)), StringComparison.Ordinal);
        Assert.Contains("أيام مبررة وحدها", Problem(Order(contract, (1, 5))), StringComparison.Ordinal);
        Assert.Null(Problem(Days(0, 5)));
    }

    [Theory]
    [InlineData(1_999, 0, false, false)]
    [InlineData(2_000, 0, true, false)]   // أربعة أخماس الحد
    [InlineData(0, 2_500, true, false)]
    [InlineData(100, 2_501, false, true)]
    [InlineData(0, 0, false, false)]
    public void Four_fifths_of_the_limit_is_near(int increases, int decreases, bool near, bool over)
    {
        var limit = SupervisionChangeRules.Limit(10_000, 25, increases, decreases);
        Assert.Equal((near, over, 2_500m), (limit.IsNear, limit.IsOver, limit.LimitValue));
        Assert.Equal(near || over, SupervisionChangeRules.LimitNotice(limit) != null);
    }

    [Fact]
    public void The_notice_names_the_direction_that_is_near()
    {
        Assert.Equal("نواقص أوامر التغيير 22% من قيمة العقد: اقتربت من حدها (25%)", SupervisionChangeRules.LimitNotice(SupervisionChangeRules.Limit(10_000, 25, 500, 2_200)));
        Assert.Equal("زيادات أوامر التغيير 30% من قيمة العقد: تجاوزت حدها (25%)", SupervisionChangeRules.LimitNotice(SupervisionChangeRules.Limit(10_000, 25, 3_000, 2_200)));
        // عقد لا تُقبل فيه أوامر: أي زيادة تتجاوز حدّه الصفري
        Assert.True(SupervisionChangeRules.Limit(10_000, 0, 1, 0).IsOver);
        Assert.False(SupervisionChangeRules.Limit(10_000, 0, 0, 0).IsOver);
    }
}

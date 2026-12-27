using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts.Commands.Create;
using Application.Features.EngineeringSupervision.Contracts.Commands.Terminate;
using Application.Features.EngineeringSupervision.Documents.Queries.GetAll;
using Application.Features.EngineeringSupervision.Penalties;
using Application.Features.EngineeringSupervision.Penalties.Commands.Create;
using Application.Features.EngineeringSupervision.Penalties.Commands.Delete;
using Application.Features.EngineeringSupervision.Penalties.Commands.Update;
using Application.Features.EngineeringSupervision.Penalties.Queries.Calculate;
using Application.Features.EngineeringSupervision.Penalties.Queries.GetAll;
using Application.Features.EngineeringSupervision.Penalties.Queries.GetById;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>غرامة التأخير: أيامها ونسبتها وسقفها، وكتابها من المسودة إلى الأرشيف</summary>
public sealed class SupervisionPenaltyTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private static SupervisionPenaltyFormDto Form(int contractId, int justified = 0, decimal? statements = null, DateTime? to = null) =>
        new() { ContractId = contractId, DocumentDate = DateTime.Today, JustifiedDays = justified, StatementsTotal = statements, DelayTo = to };

    private Task<SupervisionPenaltyDto> Add(SupervisionPenaltyFormDto form, int user = Head) => _w.As(user, new CreateSupervisionPenaltyCommand(form));

    private Task<SupervisionPenaltyDto> Get(int id, int user = Head) => _w.As(user, new GetSupervisionPenaltyByIdQuery(id));

    private async Task Refused<TException>(string message, Func<Task> run) where TException : Exception =>
        Assert.Contains(message, (await Assert.ThrowsAsync<TException>(run)).Message, StringComparison.Ordinal);

    // ════════════════════ الحساب ════════════════════

    // كتاب قسم العقود: 147 يوماً، منها 21 جمعة و45 يوماً مبرراً، وغرامة 1% يومياً حتى 20%
    [Fact]
    public void The_letter_of_the_contracts_department_is_reproduced()
    {
        var from = new DateTime(2025, 7, 1);
        var to = from.AddDays(147);
        var contract = new SupervisionContract
        {
            CommencementDate = from.AddDays(-90), DurationDays = 90, ActualEndDate = to, Value = 40_000, DailyPenaltyPercent = 1, PenaltyCapPercent = 20
        };
        var penalty = new SupervisionPenalty { JustifiedDays = 45, StatementsTotal = 52_000.5m };
        SupervisionPenaltyRules.Calculate(penalty, contract, typedEnd: DateTime.MaxValue);   // يُهمل: انتهت أعماله
        Assert.Equal((from, to, 147, 21, 81), (penalty.DelayFrom, penalty.DelayTo, penalty.CalendarDays, penalty.FridayDays,
            SupervisionPenaltyRules.EffectiveDays(penalty.CalendarDays, penalty.FridayDays, penalty.JustifiedDays)));
        Assert.Equal((20m, 52_000.5m, 10_400.10m), (penalty.AppliedPercent, penalty.BaseAmount, penalty.Amount));
        // الأكبر من قيمة العقد ومجموع الكشوف
        penalty.StatementsTotal = 30_000;
        SupervisionPenaltyRules.Calculate(penalty, contract, null);
        Assert.Equal((40_000m, 8_000m), (penalty.BaseAmount, penalty.Amount));
    }

    // الجمعة 2025-07-04
    [Theory]
    [InlineData("2025-07-01", "2025-07-03", 0)]
    [InlineData("2025-07-01", "2025-07-04", 1)]
    [InlineData("2025-07-03", "2025-07-04", 1)]
    [InlineData("2025-07-04", "2025-07-05", 0)]   // يوم الإنجاز نفسه ليس من التأخير
    [InlineData("2025-07-04", "2025-07-10", 0)]
    [InlineData("2025-07-04", "2025-07-11", 1)]
    [InlineData("2025-07-05", "2025-07-18", 2)]
    [InlineData("2025-07-01", "2025-07-01", 0)]
    public void Fridays_are_those_after_the_planned_end(string after, string to, int expected)
    {
        var (from, until) = (DateTime.Parse(after), DateTime.Parse(to));
        Assert.Equal(expected, SupervisionPenaltyRules.Fridays(from, until));
        Assert.Equal(Enumerable.Range(1, (until - from).Days).Count(i => from.AddDays(i).DayOfWeek == DayOfWeek.Friday), SupervisionPenaltyRules.Fridays(from, until));
    }

    [Theory]
    [InlineData(6, 1, null, 20, 6)]
    [InlineData(25, 1, null, 20, 20)]
    [InlineData(3, 0.25, null, 20, 0.75)]
    [InlineData(10, 1, 10, 100, 10)]    // تتضاعف كل عشرة أيام: 1% ثم 2% ثم 4%
    [InlineData(15, 1, 10, 100, 20)]
    [InlineData(25, 1, 10, 100, 50)]
    [InlineData(25, 1, 10, 20, 20)]
    [InlineData(5, 0, 10, 20, 0)]
    [InlineData(5, 1, null, 0, 0)]
    [InlineData(10_000, 0.0001, 1, 20, 20)]   // تضاعف يومي لا يفيض
    public void The_percent_grows_to_its_cap(int days, double daily, int? doublesEvery, double cap, double expected) =>
        Assert.Equal((decimal)expected, SupervisionPenaltyRules.Percent(days, (decimal)daily, doublesEvery, (decimal)cap));

    // ════════════════════ الكتاب ════════════════════

    [Fact]
    public async Task The_letter_takes_its_numbers_from_the_contract()
    {
        _w.AddSigners();
        var project = await _w.Open();
        var contract = await _w.AddEnded(project.Id, 110, 3);   // الإنجاز قبل 20 يوماً
        var fridays = SupervisionPenaltyRules.Fridays(Day(-20), Day(-3));
        var days = 17 - fridays - 4;
        var calculated = await _w.As(Head, new CalculateSupervisionPenaltyQuery(contract.Id, null, 4, 12_000));
        var letter = await Add(Form(contract.Id, 4, 12_000));
        Assert.Equal((Day(-20), Day(-3), 17, fridays, 4, days), (letter.DelayFrom, letter.DelayTo, letter.CalendarDays, letter.FridayDays, letter.JustifiedDays, letter.EffectiveDays));
        Assert.Equal((1m, 20m, days, false, 10_000m, 12_000m, 12_000m, 120m * days),
            (letter.DailyPercent, letter.CapPercent, letter.AppliedPercent, letter.IsCapped, letter.ContractValue, letter.StatementsTotal!.Value, letter.BaseAmount, letter.Amount));
        Assert.Equal((letter.Amount, letter.EffectiveDays, "دولار أمريكي"), (calculated.Amount, calculated.EffectiveDays, calculated.CurrencyName));
        Assert.Matches(@"^PN-\d\d-0001$", letter.Document.Number);
        Assert.Empty(letter.Document.Warnings);

        // كتاب واحد لكل عقد
        await Refused<InvalidOperationException>("عدّله بدل كتابة كتاب ثانٍ", () => Add(Form(contract.Id)));

        // تغيّر انتهاء الأعمال بعد كتابته: تُحسب أرقامه من جديد عند الإرسال، ثم تثبت
        var edited = await _w.As(Head, new UpdateSupervisionPenaltyCommand(letter.Document.Id, Form(contract.Id)));
        Assert.Equal((0, 10_000m), (edited.JustifiedDays, edited.BaseAmount));
        Assert.Contains("لم يُكتب مجموع الكشوف النهائية", Assert.Single(edited.Document.Warnings), StringComparison.Ordinal);
        Assert.Contains("الأيام المبررة: 4 ← 0", _w.LogOf(SupervisionEntityType.Document, letter.Document.Id).Last().Details, StringComparison.Ordinal);
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).ActualEndDate = Day(-1));
        await _w.Submit(letter.Document.Id);
        Assert.Equal((Day(-1), 19), ((await Get(letter.Document.Id)).DelayTo, (await Get(letter.Document.Id)).CalendarDays));
        await _w.SignAll(letter.Document.Id);
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).ActualEndDate = Day(-10));
        Assert.Equal((Day(-1), "مؤرشفة"), ((await Get(letter.Document.Id)).DelayTo, (await Get(letter.Document.Id)).Document.StatusName));
        Assert.Equal([letter.Document.Id], (await _w.As(Head, new GetSupervisionPenaltiesQuery(new SupervisionDocumentFilterDto { ContractId = contract.Id }))).Items.Select(p => p.Document.Id));
        Assert.Empty((await _w.As(Stranger, new GetSupervisionPenaltiesQuery(new SupervisionDocumentFilterDto()))).Items);
    }

    [Fact]
    public async Task What_has_no_penalty_is_refused()
    {
        var project = await _w.Open();
        var onTime = await _w.AddEnded(project.Id, 80, 3);
        await Refused<InvalidOperationException>("لا تأخير في هذا العقد", () => Add(Form(onTime.Id)));
        var running = await _w.AddRunning(project.Id, 100);
        await Refused<InvalidOperationException>("لم تنتهِ أعمال العقد", () => Add(Form(running.Id)));
        var waiting = await _w.AddCertified(project.Id);
        await Refused<InvalidOperationException>("لم تُسجَّل مباشرة هذا العقد", () => Add(Form(waiting.Id)));

        var late = await _w.AddEnded(project.Id, 100, 3);   // 7 أيام فيها جمعة
        await Refused<InvalidOperationException>("كل أيام التأخير مبررة أو أيام جمعة", () => Add(Form(late.Id, 6)));
        await Refused<InvalidOperationException>("الأيام المبررة أكثر من أيام التأخير عدا أيام الجمعة (6)", () => Add(Form(late.Id, 7)));
        foreach (var bad in new[] { Form(late.Id, -1), Form(late.Id, 0, 0), Form(late.Id, 0, 10.123m), Form(late.Id, 0, null, Day(1)) })
        {
            await Assert.ThrowsAsync<ValidationException>(() => Add(bad));
            await Assert.ThrowsAsync<ValidationException>(() => _w.As(Head, new CalculateSupervisionPenaltyQuery(bad.ContractId, bad.DelayTo, bad.JustifiedDays, bad.StatementsTotal)));
        }

        // شروط عقد بلا غرامة
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == late.Id).DailyPenaltyPercent = 0);
        await Refused<InvalidOperationException>("شروط العقد بلا غرامة تأخير", () => Add(Form(late.Id)));
        Assert.Empty(_w.Read(db => db.SupervisionPenalties.ToList()));
        Assert.Matches(@"^PN-\d\d-0001$", (await Add(Form((await _w.AddEnded(project.Id, 100, 3)).Id))).Document.Number);   // المرفوض لا يستهلك رقماً
    }

    [Fact]
    public async Task A_terminated_contract_needs_its_last_day_and_the_limits_of_the_delay_are_told()
    {
        var project = await _w.Open();
        var form = ContractForm(project.Id, (await _w.AddContractor()).Id);
        form.DurationDays = 30;
        var created = await _w.As(Head, new CreateSupervisionContractCommand(form));
        await _w.Sign(created.Id);
        await _w.Certify(created.Id);
        await _w.Archive((await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.Commencement, created.Id, Day(-100)))).Id);
        await _w.As(Head, new TerminateSupervisionContractCommand(created.Id, new SupervisionReasonDto { Reason = "انسحب المقاول" }));

        await Refused<InvalidOperationException>("اكتب آخر يوم في التأخير", () => Add(Form(created.Id)));
        var letter = await Add(Form(created.Id, to: Day(-5)));
        Assert.Equal((Day(-70), Day(-5), 65, 20m, true), (letter.DelayFrom, letter.DelayTo, letter.CalendarDays, letter.AppliedPercent, letter.IsCapped));
        Assert.Contains("العقد مفسوخ", letter.Document.Warnings);
        Assert.DoesNotContain(letter.Document.Warnings, w => w.Contains("يُنظر في فسخ", StringComparison.Ordinal));   // فُسخ

        // والقائم يُنبَّه ببلوغ السقف وتجاوز الحد المتفق عليه
        var ended = await _w.AddEnded(project.Id, 130, 3);
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == ended.Id).MaxDelayDays = 15);
        var capped = await Add(Form(ended.Id));
        Assert.Contains("بلغت الغرامة سقفها (20%) — يُنظر في فسخ العقد", capped.Document.Warnings);
        Assert.Contains(capped.Document.Warnings, w => w.StartsWith("التأخير (", StringComparison.Ordinal) && w.Contains("(15 يوماً)", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Each_operation_has_its_permission()
    {
        _w.AddUser(20, Branch, "بلا غرامات", SupervisionPermissions.ViewDocuments);
        _w.AddUser(21, Branch, "المالية", SupervisionPermissions.ViewPenalties);
        var contract = await _w.AddEnded((await _w.Open()).Id, 100, 3);
        var letter = await Add(Form(contract.Id));
        // قائمة الوثائق العامة تعرض لكل مستخدم الأنواع التي يراها وحدها
        async Task<IEnumerable<int>> Kinds(int user) => (await _w.As(user, new GetSupervisionDocumentsQuery(new SupervisionDocumentFilterDto()))).Items.Select(d => d.Kind).Order();
        Assert.Equal([3, 8], await Kinds(20));
        Assert.Equal([23], await Kinds(21));
        Assert.Equal([3, 8, 23], await Kinds(Follower));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(letter.Document.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Get(letter.Document.Id, 20));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Add(Form(contract.Id), Stranger));
        Assert.Equal((false, false, false), ((await Get(letter.Document.Id, Follower)).Document.CanEdit, (await Get(letter.Document.Id, Follower)).Document.CanSubmit, (await Get(letter.Document.Id, Follower)).Document.CanDelete));
        // رقم وثيقة من نوع آخر «غير موجود» في هذه الصفحة
        var end = _w.Read(db => db.SupervisionDocuments.First(d => d.Kind == SupervisionDocumentKind.EndOfWorks).Id);
        await Refused<KeyNotFoundException>("كتاب الغرامة غير موجود", () => Get(end));
        await _w.As(Head, new DeleteSupervisionPenaltyCommand(letter.Document.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Get(letter.Document.Id));
        Assert.Equal(0, _w.Read(db => db.SupervisionPenalties.Count()));
    }
}

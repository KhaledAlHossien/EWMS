using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Attachments.Commands.Delete;
using Application.Features.EngineeringSupervision.Attachments.Commands.Update;
using Application.Features.EngineeringSupervision.Boqs.Commands.Delete;
using Application.Features.EngineeringSupervision.Changes;
using Application.Features.EngineeringSupervision.Changes.Commands.Delete;
using Application.Features.EngineeringSupervision.Changes.Commands.Update;
using Application.Features.EngineeringSupervision.Changes.Queries.GetAll;
using Application.Features.EngineeringSupervision.Changes.Queries.GetFormData;
using Application.Features.EngineeringSupervision.Changes.Queries.Preview;
using Application.Features.EngineeringSupervision.Penalties.Queries.Calculate;
using Application.Features.EngineeringSupervision.Penalties.Queries.GetById;
using Application.Features.EngineeringSupervision.Quantities.Commands.Delete;
using Domain.Enums.EngineeringSupervision;
using Domain.Enums.Notifications;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Decision = Domain.Enums.EngineeringSupervision.SupervisionApprovalDecision;
using Role = Domain.Enums.EngineeringSupervision.SupervisionSignerRole;
using Status = Domain.Enums.EngineeringSupervision.SupervisionDocumentStatus;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>أوامر التغيير: نموذجها وحدها ودراستها وتوقيعها، وأثرها على العقد وكمياته وغرامته، والتراجع عنها</summary>
public sealed class SupervisionChangeTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionChangeTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private static async Task Refused<TException>(string message, Func<Task> run) where TException : Exception =>
        Assert.Contains(message, (await Assert.ThrowsAsync<TException>(run)).Message, StringComparison.Ordinal);

    /// <summary>عقد جارٍ من 30 يوماً، قيمته 2000: بند «1» مئة بعشرة، وبند «2» خمسون بعشرين</summary>
    private async Task<(int Project, SupervisionContractDto Contract, int First, int Second)> Running(int startedDaysAgo = 30)
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, startedDaysAgo, Item("1", 100, 10), Item("2", 50, 20));
        return (project.Id, contract, contract.Items.Single(i => i.Code == "1").Id, contract.Items.Single(i => i.Code == "2").Id);
    }

    // ════════════════════ النموذج ════════════════════

    [Fact]
    public async Task An_order_shows_the_contract_before_and_after_it()
    {
        var (project, contract, first, second) = await Running();
        Assert.True(contract.CanAddChange);
        var form = ChangeForm(contract.Id, Line(first, 20), Line(second, -5), Added("ج-1", 3, 50));
        form.ExtensionDays = 15;
        var order = await _w.AddChange(form);
        Assert.Equal((2_000m, 2_000m, 250m, 2_250m), (order.ContractValue, order.ValueBefore, order.ValueChange, order.ValueAfter));
        Assert.Equal((90, 15, 105, contract.PlannedEndDate, contract.PlannedEndDate!.Value.AddDays(15)),
            (order.DurationBefore, order.ExtensionDays, order.DurationAfter, order.PlannedEndBefore, order.PlannedEndAfter!.Value));
        Assert.Equal((350m, 17.5m, 100m, 5m, 500m), (order.Limit.Increases, order.Limit.IncreasePercent, order.Limit.Decreases, order.Limit.DecreasePercent, order.Limit.LimitValue));
        Assert.Equal([("1", 100m, 20m, 120m, 200m, false), ("2", 50m, -5m, 45m, -100m, false), ("ج-1", 0m, 3m, 3m, 150m, true)],
            order.Lines.Select(l => (l.Code, l.QuantityBefore, l.QuantityChange, l.QuantityAfter, l.ValueChange, l.IsNew)));
        Assert.Equal((true, false, null, "الجهة المالكة", 3), (order.NeedsJustification, order.HasJustification, order.Sequence, order.RequestedByName, order.LinesCount));
        Assert.StartsWith("CO-", order.Document.Number, StringComparison.Ordinal);

        // المسودة لا تمس العقد، ولا يُكتب أمر لا أثر له أو على عقد لم يباشر
        var now = await _w.Contract(contract.Id);
        Assert.Equal((2_000m, 2_000m, 90, 0m), (now.Value, now.CurrentValue, now.CurrentDurationDays, now.Items[0].QuantityChange));
        await Refused<InvalidOperationException>("بلا أثر", () => _w.AddChange(ChangeForm(contract.Id)));
        var certified = await _w.AddCertified(project);
        Assert.False(certified.CanAddChange);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddChange(ChangeForm(certified.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.AddChange(form, Stranger));
    }

    [Fact]
    public async Task What_is_wrong_in_the_form_is_named()
    {
        var (_, contract, first, _) = await Running();
        SupervisionContractChangeFormDto Form(Action<SupervisionContractChangeFormDto> with, params SupervisionContractChangeLineFormDto[] lines)
        {
            var form = ChangeForm(contract.Id, lines.Length > 0 ? lines : [Line(first, 5)]);
            with(form);
            return form;
        }
        async Task Invalid(string message, SupervisionContractChangeFormDto form) =>
            Assert.Contains(message, string.Join('|', (await Assert.ThrowsAsync<ValidationException>(() => _w.AddChange(form))).Errors.Select(e => e.ErrorMessage)), StringComparison.Ordinal);

        await Invalid("اختر جهة طلب التغيير", Form(f => f.RequestedBy = 4));
        await Invalid("سبب التغيير مطلوب", Form(f => f.Reason = " "));
        await Invalid("تمديد المدة والأيام المبررة لا يجتمعان", Form(f => (f.ExtensionDays, f.JustifiedDays) = (5, 5)));
        await Invalid("القرار الاستثنائي وتعليله يُكتبان معاً", Form(f => f.ExceptionalDecision = "قرار 3"));
        await Invalid("اكتب كمية الزيادة أو النقص", Form(_ => { }, Line(first, 0)));
        await Invalid("علّل سعر البند الجديد", Form(_ => { }, new SupervisionContractChangeLineFormDto { Code = "س", Description = "و", Unit = "م", QuantityChange = 1, UnitPrice = 5 }));
        await Invalid("سعر البند الجديد مطلوب", Form(_ => { }, new SupervisionContractChangeLineFormDto { Code = "س", Description = "و", Unit = "م", QuantityChange = 1, PriceReason = "ت" }));
        await Invalid("كمية البند الجديد أكبر من الصفر", Form(_ => { }, Added("س", -1, 5)));
        await Invalid("كود البند مطلوب", Form(_ => { }, Added(" ", 1, 5)));

        await Refused<InvalidOperationException>("مكرر", () => _w.AddChange(ChangeForm(contract.Id, Line(first, 5), Line(first, 1))));
        await Refused<KeyNotFoundException>("غير موجود في هذا العقد", () => _w.AddChange(ChangeForm(contract.Id, Line(first + 900, 5))));
        await Refused<InvalidOperationException>("قيمة الأمر تُحسب منها", () => _w.AddChange(Form(f => (f.Lines, f.ValueChange) = ([], 100))));
        await Refused<InvalidOperationException>("النقص أكبر من كميته", () => _w.AddChange(ChangeForm(contract.Id, Line(first, -101))));
        Assert.Equal(0, _w.Read(db => db.SupervisionContractChanges.Count()));
    }

    [Fact]
    public async Task A_new_item_comes_from_the_current_boq_with_its_estimate_beside_it()
    {
        var project = await _w.Open();
        var boq = await _w.AddBoq(project.Id, ("1", 100, 10), ("2", 50, 18));
        var contract = await _w.AddRunning(project.Id, 30, new SupervisionContractItemFormDto { BoqItemId = boq.Items[0].Id, Quantity = 100, UnitPrice = 10 });
        var data = await _w.As(Head, new GetSupervisionChangeFormDataQuery(contract.Id));
        Assert.Equal((1_000m, 1_000m, 90, false, false), (data.Value, data.CurrentValue, data.CurrentDurationDays, data.IsLumpSum, data.OnlyJustifiedDays));
        Assert.Equal(("1", "2", 18m), (Assert.Single(data.Items).Code, Assert.Single(data.BoqItems).Code, data.BoqItems[0].EstimatedUnitPrice));

        var line = Added("يُهمل", 2, 25, boq.Items[1].Id);
        var order = await _w.AddChange(ChangeForm(contract.Id, line));
        Assert.Equal(("2", "وصف 2", 25m, 18m, "ثلاثة عروض أسعار"),
            (order.Lines[0].Code, order.Lines[0].Description, order.Lines[0].UnitPrice, order.Lines[0].EstimatedUnitPrice, order.Lines[0].PriceReason));
        await Refused<InvalidOperationException>("اكتب ما زاد في كميته بدل إضافته", () => _w.AddChange(ChangeForm(contract.Id, Added("1", 2, 25, boq.Items[0].Id))));

        // التقدير لصاحب صلاحيته وحده
        const int Writer = 90;
        _w.AddUser(Writer, Branch, "بلا أسعار تقديرية", SupervisionPermissions.ViewChanges, SupervisionPermissions.CreateChange);
        Assert.Null((await _w.ChangeOf(order.Document.Id, Writer)).Lines[0].EstimatedUnitPrice);
        Assert.Null((await _w.As(Writer, new GetSupervisionChangeFormDataQuery(contract.Id))).BoqItems[0].EstimatedUnitPrice);

        // نسخة مربوط بها أمر تغيير لا تُحذف، والبند يُختار من النسخة المعمول بها
        var second = await _w.AddBoq(project.Id, ("9", 1, 1));
        await Refused<InvalidOperationException>("أمر تغيير", () => _w.As(Head, new DeleteSupervisionBoqCommand(boq.Id)));
        await Refused<InvalidOperationException>("النسخة V1", () => _w.AddChange(ChangeForm(contract.Id, line)));
        Assert.Equal("9", (await _w.AddChange(ChangeForm(contract.Id, Added("x", 1, 1, second.Items[0].Id)))).Lines[0].Code);
    }

    [Fact]
    public async Task The_preview_saves_nothing_and_says_what_prevents_the_order()
    {
        var (_, contract, first, _) = await Running();
        // المعاينة قبل كتابة السبب وجهة الطلب
        var preview = await _w.As(Head, new PreviewSupervisionContractChangeQuery(new SupervisionContractChangeFormDto { ContractId = contract.Id, Lines = [Line(first, 45)] }));
        Assert.Equal((450m, 2_450m, null), (preview.ValueChange, preview.ValueAfter, preview.Problem));
        Assert.Contains(preview.Warnings, w => w.Contains("اقتربت أوامر التغيير من حدها (25%): بلغت 22.5%", StringComparison.Ordinal));
        preview = await _w.As(Head, new PreviewSupervisionContractChangeQuery(ChangeForm(contract.Id, Line(first, 51), Added("1", 1, 5))));
        Assert.Contains("أكبر من حد أوامر التغيير 25% (500)", preview.Problem, StringComparison.Ordinal);
        Assert.Contains("بنود جديدة كودها موجود في العقد — هل المقصود زيادة كميتها؟: 1", preview.Warnings);
        Assert.Equal((0, 0), _w.Read(db => (db.SupervisionContractChanges.Count(), db.SupervisionDocuments.Count(d => d.Kind == SupervisionDocumentKind.ChangeOrder))));
    }

    // ════════════════════ الدراسة والحد والتوقيع ════════════════════

    [Fact]
    public async Task An_order_needs_its_study_then_the_contracts_department_then_the_branch_head()
    {
        const int Writer = 90;
        _w.AddUser(Writer, Branch, "كاتب الملاحق", SupervisionPermissions.ViewChanges, SupervisionPermissions.CreateChange);
        var (_, contract, first, _) = await Running();
        var order = (await _w.AddChange(ChangeForm(contract.Id, Line(first, 20)))).Document.Id;
        await Refused<InvalidOperationException>("ارفع الدراسة التبريرية أولاً", () => _w.Submit(order));
        var study = await _w.Justification(order);
        Assert.True((await _w.ChangeOf(order)).HasJustification);
        var sent = await _w.Submit(order);
        Assert.Equal([(int)Role.Contracts, (int)Role.BranchHead], sent.Signatures.Select(s => s.Role!.Value));

        // آخر دراسة لا تُحذف ولا يُغيَّر نوعها ما دام الأمر مرسلاً، وأثره لا يبدأ قبل التوقيع الأخير
        await Refused<InvalidOperationException>("هذه آخر دراسة تبريرية لأمر التغيير", () => _w.As(Head, new DeleteSupervisionAttachmentCommand(study.Id)));
        await Refused<InvalidOperationException>("هذه آخر دراسة تبريرية لأمر التغيير",
            () => _w.As(Head, new UpdateSupervisionAttachmentCommand(study.Id, new SupervisionAttachmentFormDto { Kind = (int)SupervisionAttachmentKind.Letter })));
        await _w.Decide(sent.Signatures[0].Id, SignerOf(Role.Contracts));
        Assert.Equal(2_000m, (await _w.Contract(contract.Id)).CurrentValue);
        Assert.Equal((int)Status.Archived, (await _w.Decide(sent.Signatures[1].Id, SignerOf(Role.BranchHead))).Status);
        var after = await _w.Contract(contract.Id);
        Assert.Equal((2_000m, 2_200m, 200m), (after.Value, after.CurrentValue, after.Items.Single(i => i.Id == first) is var item ? item.QuantityChange * item.UnitPrice : 0));
        Assert.Contains(_w.NotesOf(Follower), n => n.Title == "اعتُمد أمر تغيير على عقد");
        Assert.Contains(_w.NotesOf(Writer), n => n.Title == "أمر تغيير ينتظر ملحق العقد" && n.RelatedEntityId == contract.Id);
    }

    [Fact]
    public async Task Justified_days_alone_need_no_study_and_no_annex()
    {
        var (_, contract, _, _) = await Running();
        var form = ChangeForm(contract.Id);
        form.JustifiedDays = 6;
        var order = await _w.Changed(form);
        Assert.Equal((false, false, 6), (order.NeedsJustification, order.CanAddAnnex, order.JustifiedDays));
        Assert.Empty(order.Document.Warnings);
        await Refused<InvalidOperationException>("لا ملحق له", () => _w.AddAnnex(order.Document.Id));
        Assert.Equal((6, 90, 2_000m), (await _w.Contract(contract.Id)) is var c ? (c.JustifiedDays, c.CurrentDurationDays, c.CurrentValue) : default);
        Assert.DoesNotContain(_w.NotesOf(Head), n => n.Title == "أمر تغيير ينتظر ملحق العقد");
    }

    [Fact]
    public async Task Beyond_the_limit_only_with_an_exceptional_decision()
    {
        var (_, contract, first, second) = await Running();
        await _w.Changed(ChangeForm(contract.Id, Line(first, 30)));   // 300 من 500
        var form = ChangeForm(contract.Id, Line(first, 25), Line(second, -20));   // الزيادات 550 رغم أن صافي الأمرين 150
        var order = (await _w.AddChange(form)).Document.Id;   // تُحفظ مسودةً
        await _w.Justification(order);
        await Refused<InvalidOperationException>("زيادات العقد مع هذا الأمر 550 (27.5%) أكبر من حد أوامر التغيير 25% (500)", () => _w.Submit(order));
        (form.ExceptionalDecision, form.ExceptionalReason) = ("قرار استثنائي 7 في 2026/12/20", "ضرورة إنشائية");
        var edited = await _w.As(Head, new UpdateSupervisionContractChangeCommand(order, form));
        Assert.Contains(edited.Document.Warnings, w => w.Contains("بقرار استثنائي: قرار استثنائي 7", StringComparison.Ordinal));
        await _w.Approve(order);
        var after = await _w.Contract(contract.Id);
        Assert.Equal((2_150m, 550m, 400m, true), (after.CurrentValue, after.ChangeLimit!.Increases, after.ChangeLimit.Decreases, after.ChangeLimit.IsOver));
        Assert.Contains(after.Warnings, w => w.Contains("تجاوزت حدها (25%)", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_order_waiting_for_signatures_is_measured_again_at_the_last_one()
    {
        var (_, contract, first, _) = await Running();
        var waiting = (await _w.AddChange(ChangeForm(contract.Id, Line(first, 30)))).Document.Id;
        await _w.Justification(waiting);
        var sent = await _w.Submit(waiting);
        await _w.Decide(sent.Signatures[0].Id, SignerOf(Role.Contracts));
        await _w.Changed(ChangeForm(contract.Id, Line(first, 25)));   // أمر آخر سبقه: 250
        var now = await _w.ChangeOf(waiting);
        Assert.Equal((2_250m, 125m, 550m), (now.ValueBefore, now.Lines[0].QuantityBefore, now.Limit.Increases));
        Assert.StartsWith("لا يُعتمد كما هو الآن: زيادات العقد", now.Document.Warnings[0], StringComparison.Ordinal);
        await _w.Decide(sent.Signatures[1].Id, SignerOf(Role.BranchHead));
        // التوقيع محفوظ، ولم يؤرشف: يُعاد إلى مسودة ويُعدَّل
        Assert.Equal((int)Status.PendingSignatures, (await _w.Header(waiting)).Status);
        Assert.Equal(2_250m, (await _w.Contract(contract.Id)).CurrentValue);
        await _w.ToDraft(waiting);
        await _w.As(Head, new UpdateSupervisionContractChangeCommand(waiting, ChangeForm(contract.Id, Line(first, 10))));
        await _w.Approve(waiting);
        Assert.Equal((2_350m, 2), ((await _w.Contract(contract.Id)).CurrentValue, (await _w.ChangeOf(waiting)).Sequence));
    }

    [Fact]
    public async Task A_rejected_order_is_corrected_and_sent_again()
    {
        var (_, contract, first, _) = await Running();
        var order = (await _w.AddChange(ChangeForm(contract.Id, Line(first, 20)))).Document.Id;
        await _w.Justification(order);
        var sent = await _w.Submit(order);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new UpdateSupervisionContractChangeCommand(order, ChangeForm(contract.Id, Line(first, 5)))));
        await _w.Decide(sent.Signatures[0].Id, SignerOf(Role.Contracts), Decision.Rejected, "الكمية مبالغ فيها");
        var edited = await _w.As(Head, new UpdateSupervisionContractChangeCommand(order, ChangeForm(contract.Id, Line(first, 5), Added("ج", 1, 10))));
        Assert.Equal(((int)Status.Draft, 60m), (edited.Document.Status, edited.ValueChange));
        Assert.Contains(_w.LogOf(SupervisionEntityType.Document, order), l => l.Action == SupervisionLogAction.Edited && l.Details!.Contains("القيمة", StringComparison.Ordinal));
        await _w.Approve(order);
        Assert.Equal(2_060m, (await _w.Contract(contract.Id)).CurrentValue);
    }

    // ════════════════════ الأثر ════════════════════

    [Fact]
    public async Task An_approved_order_changes_what_is_measured_and_never_the_original()
    {
        var (project, contract, first, _) = await Running(80);
        await _w.Measured(contract.Id, Day(-79), Day(-10), (first, 100));   // نصف قيمة العقد
        Assert.Equal(50m, (await _w.Contract(contract.Id)).FollowUp!.ProgressPercent);
        var form = ChangeForm(contract.Id, Line(first, 20), Added("ج-1", 10, 20));
        form.ExtensionDays = 30;
        var order = await _w.Changed(form);
        var after = await _w.Contract(contract.Id);
        Assert.Equal((2_000m, 90, 2_400m, 120, Day(-80 + 120)), (after.Value, after.DurationDays, after.CurrentValue, after.CurrentDurationDays, after.PlannedEndDate));
        Assert.Equal([("1", 100m, 20m, 120m), ("2", 50m, 0m, 50m), ("ج-1", 0m, 10m, 10m)], after.Items.Select(i => (i.Code, i.Quantity, i.QuantityChange, i.CurrentQuantity)));
        Assert.Equal((1, after.Items[2].Id), (order.Sequence, order.Lines[1].ContractItemId));
        // المنفَّذ 1000 من 2400، والبند الجديد يُقاس في المحضر التالي
        Assert.Equal(41.67m, after.FollowUp!.ProgressPercent);
        await _w.Measured(contract.Id, Day(-9), Day(-1), (first, 20), (after.Items[2].Id, 10));
        Assert.Equal(58.33m, (await _w.Contract(contract.Id)).FollowUp!.ProgressPercent);

        // وعقد بلا بنود يُكتب مبلغه
        var lump = await _w.AddRunning(project, 10);
        await Refused<InvalidOperationException>("العقد بقيمة إجمالية بلا بنود", () => _w.AddChange(ChangeForm(lump.Id, Added("ج", 1, 1))));
        var amount = ChangeForm(lump.Id);
        amount.ValueChange = -1_000;
        await _w.Changed(amount);
        Assert.Equal((10_000m, 9_000m, 1_000m), (await _w.Contract(lump.Id)) is var l ? (l.Value, l.CurrentValue, l.ChangeLimit!.Decreases) : default);
    }

    [Fact]
    public async Task Justified_days_reach_the_penalty_from_the_orders()
    {
        var project = await _w.Open();
        var late = await _w.AddEnded(project.Id, 100, 3);   // تأخر سبعة أيام بعد التسعين
        var before = await _w.As(Head, new CalculateSupervisionPenaltyQuery(late.Id, null, null));
        var form = ChangeForm(late.Id);
        form.JustifiedDays = 2;
        var draft = await _w.AddChange(form);
        var waiting = await _w.As(Head, new CalculateSupervisionPenaltyQuery(late.Id, null, null));
        Assert.Equal((0, before.EffectiveDays), (waiting.JustifiedDays, waiting.EffectiveDays));
        await _w.Approve(draft.Document.Id);
        var after = await _w.As(Head, new CalculateSupervisionPenaltyQuery(late.Id, null, null));
        Assert.Equal((2, before.EffectiveDays - 2), (after.JustifiedDays, after.EffectiveDays));

        // كتاب الغرامة حُسب: أمر جديد لا يُعتمد حتى يُعاد الكتاب، والأمر الذي بُني عليه لا يُتراجع عنه
        var letter = await _w.AddPenalty(late.Id);
        Assert.Equal(2, letter.JustifiedDays);
        await _w.Approve(letter.Document.Id);
        form.JustifiedDays = 1;
        var next = await _w.AddChange(form);
        await Refused<InvalidOperationException>($"{letter.Document.Number} حُسبت قبل هذا الأمر", () => _w.Submit(next.Document.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.ToDraft(draft.Document.Id));
        await _w.ToDraft(letter.Document.Id);
        Assert.Contains((await Letter()).Document.Warnings, m => m.Contains($"للعقد أوامر تغيير لم تُعتمد بعد: {next.Document.Number}", StringComparison.Ordinal));
        await _w.Approve(next.Document.Id);
        Assert.Contains((await Letter()).Document.Warnings, m => m.Contains("تُحسب الغرامة من جديد عند الإرسال", StringComparison.Ordinal));
        await _w.Approve(letter.Document.Id);
        Assert.Equal((3, before.EffectiveDays - 3), (await Letter()) is var last ? (last.JustifiedDays, last.EffectiveDays) : default);

        Task<SupervisionPenaltyDto> Letter() => _w.As(Head, new GetSupervisionPenaltyByIdQuery(letter.Document.Id));
    }

    [Fact]
    public async Task An_extension_moves_the_end_and_the_penalty_with_it()
    {
        var project = await _w.Open();
        var late = await _w.AddEnded(project.Id, 100, 3);
        Assert.Equal(7, late.FollowUp!.DelayDays);
        var form = ChangeForm(late.Id);
        form.ExtensionDays = 7;
        await _w.Changed(form);
        var after = await _w.Contract(late.Id);
        Assert.Equal((97, Day(-3), 0), (after.CurrentDurationDays, after.PlannedEndDate, after.FollowUp!.DelayDays));
        await Refused<InvalidOperationException>("لا تأخير في هذا العقد", () => _w.AddPenalty(late.Id));
    }

    // ════════════════════ التراجع ════════════════════

    [Fact]
    public async Task Undoing_returns_the_contract_as_it_was_the_last_order_first()
    {
        var (_, contract, first, second) = await Running();
        var form = ChangeForm(contract.Id, Line(first, 20), Added("ج-1", 5, 10));
        form.ExtensionDays = 10;
        var one = await _w.Changed(form);
        var two = await _w.Changed(ChangeForm(contract.Id, Line(second, -10)));
        Assert.Equal((1, 2), (one.Sequence, two.Sequence));
        await Refused<InvalidOperationException>(two.Document.Number, () => _w.ToDraft(one.Document.Id));
        await _w.ToDraft(two.Document.Id);
        Assert.Equal((2_250m, 0m), (await _w.Contract(contract.Id)) is var c ? (c.CurrentValue, c.ChangeLimit!.Decreases) : default);
        await _w.ToDraft(one.Document.Id);
        var after = await _w.Contract(contract.Id);
        Assert.Equal((2_000m, 90, 2, null), (after.CurrentValue, after.CurrentDurationDays, after.Items.Count, (await _w.ChangeOf(one.Document.Id)).Sequence));
        Assert.All(after.Items, i => Assert.Equal(0m, i.QuantityChange));
        // ويُعتمد ثانية كما هو، أو يُحذف
        await _w.Approve(one.Document.Id);
        Assert.Equal((2_250m, 3), (await _w.Contract(contract.Id)) is var again ? (again.CurrentValue, again.Items.Count) : default);
        await _w.Unattach(two.Document.Id);
        await _w.As(Head, new DeleteSupervisionContractChangeCommand(two.Document.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionContractChangeCommand(one.Document.Id)));
    }

    [Fact]
    public async Task An_item_the_order_added_keeps_it_once_it_is_used()
    {
        var (_, contract, _, _) = await Running();
        var order = await _w.Changed(ChangeForm(contract.Id, Added("ج-1", 5, 10)));
        var added = order.Lines.Single().ContractItemId!.Value;
        var report = await _w.Measured(contract.Id, Day(-20), Day(-10), (added, 2));
        await Refused<InvalidOperationException>("ج-1", () => _w.ToDraft(order.Document.Id));
        await _w.ToDraft(report.Document.Id);
        await Refused<InvalidOperationException>("احذفها من تلك الوثائق أولاً", () => _w.ToDraft(order.Document.Id));   // المسودة تذكره أيضاً
        await _w.Unattach(report.Document.Id);
        await _w.As(Head, new DeleteSupervisionQuantityReportCommand(report.Document.Id));
        await _w.ToDraft(order.Document.Id);
        Assert.Equal(2, (await _w.Contract(contract.Id)).Items.Count);
    }

    [Fact]
    public async Task Orders_stop_at_the_acceptance()
    {
        var project = await _w.Open();
        var accepted = await _w.AddAccepted(project.Id);
        Assert.False(accepted.CanAddChange);
        await Refused<InvalidOperationException>("أمر التغيير لعقد لم يُستلم", () => _w.AddChange(ChangeForm(accepted.Id)));
        // المفسوخ: أيامه المبررة وحدها
        var (_, contract, first, _) = await Terminated(project.Id);
        await Refused<InvalidOperationException>("تُسجَّل له أيام مبررة وحدها", () => _w.AddChange(ChangeForm(contract.Id, Line(first, 5))));
        var data = await _w.As(Head, new GetSupervisionChangeFormDataQuery(contract.Id));
        Assert.True(data.OnlyJustifiedDays);
        var days = ChangeForm(contract.Id);
        days.JustifiedDays = 3;
        await _w.Changed(days);
        Assert.Equal(3, (await _w.Contract(contract.Id)).JustifiedDays);
    }

    private async Task<(int Project, SupervisionContractDto Contract, int First, int Second)> Terminated(int project)
    {
        var contract = await _w.AddRunning(project, 30, Item("1", 100, 10), Item("2", 50, 20));
        _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).Status = SupervisionContractStatus.Terminated);
        return (project, contract, contract.Items[0].Id, contract.Items[1].Id);
    }

    // ════════════════════ القائمة والحدود ════════════════════

    [Fact]
    public async Task The_list_is_limited_to_the_branch_and_its_flags_match()
    {
        var (_, contract, first, _) = await Running();
        var order = await _w.Changed(ChangeForm(contract.Id, Line(first, 20)));
        await _w.AddChange(ChangeForm(contract.Id, Line(first, 1)));
        var page = await _w.As(Head, new GetSupervisionContractChangesQuery(new SupervisionDocumentFilterDto { ContractId = contract.Id }));
        Assert.Equal(2, page.TotalCount);
        var row = page.Items.Single(i => i.Document.Id == order.Document.Id);
        Assert.Equal((200m, 2_200m, 1, true, 10m), (row.ValueChange, row.ValueAfter, row.LinesCount, row.CanAddAnnex, row.Limit.IncreasePercent));
        Assert.Empty(row.Lines);   // في التفاصيل وحدها
        Assert.False((await _w.As(Follower, new GetSupervisionContractChangesQuery(new SupervisionDocumentFilterDto()))).Items.Any(i => i.CanAddAnnex));
        Assert.Equal(0, (await _w.As(Stranger, new GetSupervisionContractChangesQuery(new SupervisionDocumentFilterDto()))).TotalCount);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.ChangeOf(order.Document.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionChangeFormDataQuery(contract.Id)));
        Assert.DoesNotContain(_w.NotesOf(Stranger), n => n.Type == NotificationType.SupervisionNextStep);
        // الأثر في السجل نص يُقرأ
        Assert.Contains(_w.LogOf(SupervisionEntityType.Document, order.Document.Id), l => l.Details?.Contains("200", StringComparison.Ordinal) == true);
        Assert.Equal(SupervisionChangeRules.NearPercent, 80m);
    }
}

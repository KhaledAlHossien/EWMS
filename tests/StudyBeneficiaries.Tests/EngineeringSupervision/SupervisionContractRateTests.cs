using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts.Commands.Cancel;
using Application.Features.EngineeringSupervision.Contracts.Commands.Create;
using Application.Features.EngineeringSupervision.Contracts.Commands.SetExchangeRate;
using Application.Features.EngineeringSupervision.Contracts.Commands.Terminate;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetAll;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using ContractStatus = Domain.Enums.EngineeringSupervision.SupervisionContractStatus;
using Kind = Domain.Enums.EngineeringSupervision.SupervisionDocumentKind;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>سعر صرف العقد بعد توقيعه، وما تقوله واجهة العقد عما يُضاف إليه، وفلتر العقود الموقّعة</summary>
public sealed class SupervisionContractRateTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private Task<SupervisionContractDto> Rate(int contractId, decimal rate, byte[]? version = null, int user = Head) =>
        _w.As(user, new SetSupervisionContractExchangeRateCommand(contractId, new SupervisionExchangeRateFormDto { UsdToSypRate = rate, RowVersion = version }));

    private static async Task Refused(string message, Func<Task> run) =>
        Assert.Contains(message, (await Assert.ThrowsAsync<InvalidOperationException>(run)).Message, StringComparison.Ordinal);

    private async Task<SupervisionContractDto> AddSyp(int projectId, decimal value)
    {
        var form = ContractForm(projectId, (await _w.AddContractor($"مقاول {Guid.NewGuid():N}")).Id, value);
        form.Currency = (int)SupervisionCurrency.Syp;
        return await _w.As(Head, new CreateSupervisionContractCommand(form));
    }

    [Fact]
    public async Task The_rate_is_written_after_signing_and_brings_back_the_project_progress()
    {
        const string missing = "العقد بالدولار بلا سعر صرف، وفي المشروع عقد بالليرة: لا يُحسب إنجاز المشروع قبل كتابته";
        var project = await _w.Open();
        var usd = await _w.AddEnded(project.Id);   // 10,000 دولار، منجز 100%
        Assert.DoesNotContain(missing, usd.Warnings);
        Assert.Equal(100m, (await _w.Project(project.Id)).FollowUp!.ProgressPercent);

        var syp = await AddSyp(project.Id, 1_000_000m);
        Assert.DoesNotContain(missing, (await _w.Contract(usd.Id)).Warnings);   // عقد الليرة لم يُوقَّع بعد
        await _w.Sign(syp.Id);
        Assert.Null((await _w.Project(project.Id)).FollowUp!.ProgressPercent);
        usd = await _w.Contract(usd.Id);
        Assert.Contains(missing, usd.Warnings);
        Assert.Equal((true, false), (usd.CanSetExchangeRate, usd.CanEdit));

        var logs = _w.LogOf(SupervisionEntityType.Contract, usd.Id).Count;
        var saved = await Rate(usd.Id, 100m, usd.RowVersion);
        Assert.Equal((100m, 10_000m), (saved.UsdToSypRate, saved.Value));
        Assert.DoesNotContain(missing, saved.Warnings);
        Assert.Equal(50m, (await _w.Project(project.Id)).FollowUp!.ProgressPercent);   // مليون ليرة منجزة من مليونين
        var log = _w.LogOf(SupervisionEntityType.Contract, usd.Id).Last();
        Assert.StartsWith("كتب سعر صرف العقد", log.Title, StringComparison.Ordinal);
        Assert.Equal("سعر الصرف: (فارغ) ← 100", log.Details);

        // تعديله: القديم والجديد في السجل، ونفس القيمة لا سطر لها، ونسخة قديمة تُرفض
        await Assert.ThrowsAsync<SupervisionConflictException>(() => Rate(usd.Id, 300m, usd.RowVersion));
        await Rate(usd.Id, 300m);
        Assert.Equal("سعر الصرف: 100 ← 300", _w.LogOf(SupervisionEntityType.Contract, usd.Id).Last().Details);
        await Rate(usd.Id, 300m);
        Assert.Equal(logs + 2, _w.LogOf(SupervisionEntityType.Contract, usd.Id).Count);
        Assert.Equal(75m, (await _w.Project(project.Id)).FollowUp!.ProgressPercent);
    }

    [Fact]
    public async Task The_rate_belongs_to_a_dollar_contract_that_counts_in_an_open_project()
    {
        var project = await _w.Open();
        var usd = await _w.AddContract(project.Id);
        Assert.True(usd.CanSetExchangeRate);   // وقيد الإعداد أيضاً
        Assert.False((await _w.Contract(usd.Id, Follower)).CanSetExchangeRate);
        Assert.Contains("رقم موجب", (await Assert.ThrowsAsync<ValidationException>(() => Rate(usd.Id, 0))).Message, StringComparison.Ordinal);
        Assert.Contains("بست منازل", (await Assert.ThrowsAsync<ValidationException>(() => Rate(usd.Id, 1.1234567m))).Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Rate(usd.Id, 5, user: Stranger));

        var syp = await AddSyp(project.Id, 500);
        Assert.False(syp.CanSetExchangeRate);
        await Refused("بالليرة السورية", () => Rate(syp.Id, 5));

        await _w.Sign(usd.Id);
        await _w.As(Head, new TerminateSupervisionContractCommand(usd.Id, new SupervisionReasonDto { Reason = "خلاف" }));
        Assert.False((await _w.Contract(usd.Id)).CanSetExchangeRate);
        await Refused("العقد مفسوخ", () => Rate(usd.Id, 5));

        var other = await _w.AddContract(project.Id);
        _w.Change(db => db.SupervisionProjects.Single().Status = SupervisionProjectStatus.Completed);
        Assert.False((await _w.Contract(other.Id)).CanSetExchangeRate);
        await Refused("المشروع مكتمل", () => Rate(other.Id, 5));
    }

    // ════════════════════ ما يُضاف إلى العقد ════════════════════

    [Fact]
    public async Task The_contract_says_which_documents_it_takes_now()
    {
        int[] archive = [(int)Kind.AreaBook, (int)Kind.DailyReport, (int)Kind.MeetingMinutes, (int)Kind.OtherPaper];
        var project = await _w.Open();
        Assert.Equal((true, false), (project.CanAddDocument, (await _w.Project(project.Id, Follower)).CanAddDocument));

        void Is(SupervisionContractDto contract, bool field, params Kind[] kinds)
        {
            Assert.Equal(kinds.Select(k => (int)k).Concat(archive).Order(), contract.AddableDocumentKinds.Order());
            Assert.Equal((true, field, field, field), (contract.CanAddDocument, contract.CanAddVisit, contract.CanAddQuantityReport, contract.CanAddMaterialReport));
        }
        var preparing = await _w.AddContract(project.Id);
        Is(preparing, false, Kind.ExecutionCommittee, Kind.SiteReceipt);
        Is(await _w.Sign(preparing.Id), true, Kind.ExecutionCommittee, Kind.SiteReceipt, Kind.Commencement, Kind.EndOfWorks);
        var ended = await _w.AddEnded(project.Id);
        Is(ended, true, Kind.ExecutionCommittee, Kind.SiteReceipt, Kind.Commencement, Kind.EndOfWorks, Kind.ProvisionalCommittee);

        // ما في القائمة يقبله الخادم، وما ليس فيها يرفضه
        foreach (var kind in SupervisionDocumentRules.GeneralContractKinds)
        {
            var form = DocumentForm(project.Id, kind, preparing.Id, SupervisionDocumentRules.IsMilestone(kind) ? Day(0) : null);
            if (kind == Kind.SiteReceipt) form.SiteHandoverDate = Day(0);
            if (SupervisionDocumentRules.IsCommittee(kind)) form.Members = [ChairedBy(null, "م. رئيس"), With(null, "م. عضو")];
            if (kind is Kind.ProvisionalCommittee or Kind.FinalCommittee) form.Source = (int)SupervisionDocumentSource.Administration;
            if ((await _w.Contract(preparing.Id)).AddableDocumentKinds.Contains((int)kind)) await _w.AddDocument(form);
            else await Assert.ThrowsAsync<InvalidOperationException>(() => _w.AddDocument(form));
        }

        Is(await _w.AddFinished(project.Id), false);
        var cancelled = await _w.AddContract(project.Id);
        await _w.As(Head, new CancelSupervisionContractCommand(cancelled.Id, new SupervisionReasonDto { Reason = "خطأ" }));
        var none = await _w.Contract(cancelled.Id);
        Assert.Equal((false, 0, false), (none.CanAddDocument, none.AddableDocumentKinds.Count, none.CanAddVisit));

        // لمن يملك الإضافة وحده، وفي مشروع مفتوح
        var seen = await _w.Contract(ended.Id, Follower);
        Assert.Equal((false, 0, false, false, false), (seen.CanAddDocument, seen.AddableDocumentKinds.Count, seen.CanAddVisit, seen.CanAddQuantityReport, seen.CanAddMaterialReport));
        _w.Change(db => db.SupervisionProjects.Single().Status = SupervisionProjectStatus.Cancelled);
        Assert.False((await _w.Contract(ended.Id)).CanAddDocument || (await _w.Contract(ended.Id)).CanAddVisit || (await _w.Project(project.Id)).CanAddDocument);
    }

    [Fact]
    public async Task Signed_contracts_are_found_whatever_became_of_them()
    {
        var project = await _w.Open();
        foreach (var status in Enum.GetValues<ContractStatus>())
        {
            var contract = await _w.AddContract(project.Id);
            _w.Change(db => db.SupervisionContracts.Single(c => c.Id == contract.Id).Status = status);
        }
        async Task<List<int>> Found(bool? signed) =>
            (await _w.As(Head, new GetSupervisionContractsQuery(new SupervisionContractFilterDto { Signed = signed, PageSize = 100 }))).Items.Select(c => c.Status).Order().ToList();

        Assert.Equal(Enum.GetValues<ContractStatus>().Where(SupervisionDocumentRules.IsSigned).Select(s => (int)s).Order(), await Found(true));
        Assert.Equal(new[] { (int)ContractStatus.Preparing, (int)ContractStatus.Cancelled }.Order(), await Found(false));
        Assert.Equal(Enum.GetValues<ContractStatus>().Length, (await Found(null)).Count);
    }
}

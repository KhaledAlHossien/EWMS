using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Delete;
using Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Update;
using Application.Features.EngineeringSupervision.Changes.Annexes.Queries.GetById;
using Application.Features.EngineeringSupervision.Changes.Commands.Delete;
using Application.Features.EngineeringSupervision.Changes.Commands.Update;
using Application.Features.EngineeringSupervision.Documents.Queries.GetAll;
using Application.Features.EngineeringSupervision.Documents.Queries.GetPrint;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;
using Role = Domain.Enums.EngineeringSupervision.SupervisionSignerRole;
using Status = Domain.Enums.EngineeringSupervision.SupervisionDocumentStatus;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>ملحق العقد: وثيقة تابعة لأمر تغيير معتمد، واحد لكل أمر، بصورة موقّعة، ولا أثر له بنفسه</summary>
public sealed class SupervisionAnnexTests : IDisposable
{
    private readonly SupervisionWorld _w = new();

    public SupervisionAnnexTests() => _w.AddSigners();

    public void Dispose() => _w.Dispose();

    private static async Task Refused<TException>(string message, Func<Task> run) where TException : Exception =>
        Assert.Contains(message, (await Assert.ThrowsAsync<TException>(run)).Message, StringComparison.Ordinal);

    private Task<SupervisionContractAnnexDto> Annex(int id, int user = Head) => _w.As(user, new GetSupervisionContractAnnexByIdQuery(id));

    private async Task<(SupervisionContractDto Contract, SupervisionContractChangeDto Order)> Ordered()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 30, Item("1", 100, 10));
        var form = ChangeForm(contract.Id, Line(contract.Items[0].Id, 20));
        form.ExtensionDays = 12;
        return (contract, await _w.Changed(form));
    }

    [Fact]
    public async Task An_annex_follows_its_order_and_carries_its_effect()
    {
        var (contract, order) = await Ordered();
        Assert.True(order.CanAddAnnex);
        Assert.Equal(["لم يصدر ملحق العقد عن هذا الأمر بعد"], order.Document.Warnings);
        var annex = await _w.AddAnnex(order.Document.Id);
        Assert.StartsWith("CA-", annex.Document.Number, StringComparison.Ordinal);
        Assert.Equal((order.Document.Id, "الجهة المالكة", 200m, 12, 1), (annex.Change.Document.Id, annex.Change.RequestedByName, annex.Change.ValueChange, annex.Change.ExtensionDays, annex.Change.Lines.Count));
        order = await _w.ChangeOf(order.Document.Id);
        Assert.Equal((annex.Document.Id, false), (order.Annex!.Id, order.CanAddAnnex));
        Assert.Contains("لم يُعتمد بعد", Assert.Single(order.Document.Warnings), StringComparison.Ordinal);
        await Refused<InvalidOperationException>($"لأمر التغيير ملحق: {annex.Document.Number}", () => _w.AddAnnex(order.Document.Id));

        // يوقّعه قسم العقود ثم رئيس الفرع، والمقاول على الورق: صورته تلزم دائماً
        var sent = await _w.Submit(annex.Document.Id);
        Assert.Equal((true, false), (sent.NeedsScan, sent.HasSignedScan));
        Assert.Equal([(int)Role.Contracts, (int)Role.BranchHead], sent.Signatures.Select(s => s.Role!.Value));
        await _w.SignAll(annex.Document.Id);
        Assert.Equal((int)Status.PendingSignatures, (await _w.Header(annex.Document.Id)).Status);
        await _w.Archive(annex.Document.Id);
        Assert.Contains(_w.NotesOf(Follower), n => n.Title == "اعتُمد ملحق عقد" && n.Message.Contains(order.Document.Number, StringComparison.Ordinal));
        Assert.Empty((await _w.ChangeOf(order.Document.Id)).Document.Warnings);
        // لا أثر للملحق نفسه: القيمة والمدة كما تركهما الأمر
        Assert.Equal((1_200m, 102), (await _w.Contract(contract.Id)) is var c ? (c.CurrentValue, c.CurrentDurationDays) : default);

        // الأمر لا يُتراجع عنه وله ملحق
        await Refused<InvalidOperationException>(annex.Document.Number, () => _w.ToDraft(order.Document.Id));
        await _w.ToDraft(annex.Document.Id);
        await _w.ToDraft(order.Document.Id);   // ومع ملحق مسودة يُصحَّح الأمر، ولا يُحذف ولا يصير بلا ما يُكتب في ملحقه
        Assert.Equal(1_000m, (await _w.Contract(contract.Id)).CurrentValue);
        await Refused<InvalidOperationException>("أمر التغيير لم يُعتمد", () => _w.Submit(annex.Document.Id));
        await _w.Unattach(order.Document.Id);
        await Refused<InvalidOperationException>($"ملحق عقد {annex.Document.Number}", () => _w.As(Head, new DeleteSupervisionContractChangeCommand(order.Document.Id)));
        var days = ChangeForm(contract.Id);
        days.JustifiedDays = 4;
        await Refused<InvalidOperationException>("احذف الملحق أولاً", () => _w.As(Head, new UpdateSupervisionContractChangeCommand(order.Document.Id, days)));
        await _w.Unattach(annex.Document.Id);
        await _w.As(Head, new DeleteSupervisionContractAnnexCommand(annex.Document.Id));
        await _w.As(Head, new UpdateSupervisionContractChangeCommand(order.Document.Id, days));
        await _w.As(Head, new DeleteSupervisionContractChangeCommand(order.Document.Id));
    }

    [Fact]
    public async Task An_annex_comes_only_from_an_approved_order()
    {
        var project = await _w.Open();
        var contract = await _w.AddRunning(project.Id, 30, Item("1", 100, 10));
        var draft = await _w.AddChange(ChangeForm(contract.Id, Line(contract.Items[0].Id, 5)));
        Assert.False(draft.CanAddAnnex);
        await Refused<InvalidOperationException>("يصدر الملحق عن أمر معتمد", () => _w.AddAnnex(draft.Document.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.AddAnnex(999));
        var letter = await _w.AddDocument(DocumentForm(project.Id, SupervisionDocumentKind.EndOfWorks, contract.Id, Day(0)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.AddAnnex(letter.Id));   // وثيقة أخرى ليست أمراً
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.AddAnnex(draft.Document.Id, Stranger));
    }

    [Fact]
    public async Task Editing_an_annex_keeps_its_order()
    {
        var (_, order) = await Ordered();
        var annex = await _w.AddAnnex(order.Document.Id);
        var edited = await _w.As(Head, new UpdateSupervisionContractAnnexCommand(annex.Document.Id, new SupervisionContractAnnexFormDto
        {
            ChangeId = 777, DocumentDate = Day(-1), PaperNumber = "م-1", Summary = "نص معدّل", RowVersion = annex.Document.RowVersion
        }));
        Assert.Equal((order.Document.Id, "م-1", Day(-1)), (edited.Change.Document.Id, edited.Document.PaperNumber, edited.Document.DocumentDate));
        Assert.Contains(edited.Document.Warnings, m => m.Contains("تاريخ الملحق قبل تاريخ أمر التغيير", StringComparison.Ordinal));
        Assert.Contains(_w.LogOf(SupervisionEntityType.Document, annex.Document.Id), l => l.Action == SupervisionLogAction.Edited);
    }

    [Fact]
    public async Task A_signer_sees_the_order_through_the_annex_without_its_signatures()
    {
        var (_, order) = await Ordered();
        var annex = await _w.AddAnnex(order.Document.Id);
        await _w.Submit(annex.Document.Id);
        var seen = await Annex(annex.Document.Id, SignerOf(Role.Contracts));   // لا يملك عرض الأوامر
        Assert.Equal((200m, 0), (seen.Change.ValueChange, seen.Change.Document.Signatures.Count));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Annex(annex.Document.Id, SignerOf(Role.Finance)));
    }

    [Fact]
    public async Task Both_documents_print_the_contract_as_it_was_on_their_date()
    {
        var (contract, order) = await Ordered();
        var annex = await _w.AddAnnex(order.Document.Id);
        var end = contract.PlannedEndDate!.Value;
        var printed = await _w.As(Head, new GetSupervisionDocumentPrintQuery(annex.Document.Id));
        Assert.Equal((102, end.AddDays(12)), (printed.DurationDaysAtDate, printed.PlannedEndAtDate));
        printed = await _w.As(Head, new GetSupervisionDocumentPrintQuery(order.Document.Id));   // الأمر نفسه: قبل أثره
        Assert.Equal((90, end), (printed.DurationDaysAtDate, printed.PlannedEndAtDate));
        // وفي قائمة الوثائق بنوعيهما
        var list = await _w.As(Head, new GetSupervisionDocumentsQuery(new SupervisionDocumentFilterDto { ContractId = contract.Id }));
        Assert.Contains(list.Items, d => d.Kind == (int)SupervisionDocumentKind.ChangeOrder && d.KindName == "أمر تغيير");
        Assert.Contains(list.Items, d => d.Kind == (int)SupervisionDocumentKind.ContractAnnex && d.KindName == "ملحق عقد");
    }

}

using Application.DTOs.Request.EngineeringSupervision;
using Application.Features.EngineeringSupervision;
using Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByContractor;
using Application.Features.EngineeringSupervision.Attachments.Commands.Delete;
using Application.Features.EngineeringSupervision.Attachments.Commands.Update;
using Application.Features.EngineeringSupervision.Attachments.Queries.GetByOwner;
using Application.Features.EngineeringSupervision.Attachments.Queries.GetFile;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Interfaces.Common;
using Domain.Enums.EngineeringSupervision;
using Xunit;
using static StudyBeneficiaries.Tests.EngineeringSupervision.SupervisionWorld;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>المرفقات: أصحابها وصلاحياتهم، نوع الملف من محتواه، والمجلد ومنظّفه</summary>
public sealed class SupervisionAttachmentTests : IDisposable
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 16, .. "JFIF\0"u8, .. new byte[40], 0xFF, 0xD9];
    private static readonly byte[] Heic = [0, 0, 0, 24, .. "ftypheic"u8, 0, 0, 0, 0, .. "mif1heic"u8];

    private readonly SupervisionWorld _w = new();

    public void Dispose() => _w.Dispose();

    private Task<List<Application.DTOs.Response.EngineeringSupervision.SupervisionAttachmentDto>> Files(SupervisionEntityType type, int id, int user = Head) =>
        _w.As(user, new GetSupervisionAttachmentsQuery((int)type, id));

    private string KeyOf(int id) => _w.Read(db => db.SupervisionAttachments.Single(a => a.Id == id).StorageKey);

    [Fact]
    public async Task Every_owner_keeps_its_files_in_its_folder()
    {
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        var guarantee = await _w.AddGuarantee(contract.Id);
        var letter = await _w.Attach(SupervisionEntityType.Project, project.Id, @"C:\صور\كتاب التكليف.pdf");
        Assert.Equal(("كتاب التكليف.pdf", "application/pdf", (long)Pdf.Length, true, "كتاب"), (letter.FileName, letter.ContentType, letter.Size, letter.Previewable, letter.KindName));
        var photo = await _w.Attach(SupervisionEntityType.Contract, contract.Id, "موقع.jpg", Jpeg);
        var release = await _w.Attach(SupervisionEntityType.Guarantee, guarantee.Id);
        var register = await _w.Attach(SupervisionEntityType.Contractor, contract.ContractorId);

        // ملفات المشروع وعقوده وكفالاته في مجلد واحد، والمقاول المشترك في مجلده
        Assert.All([letter.Id, photo.Id, release.Id], id => Assert.StartsWith($"supervision/projects/{project.Id}/", KeyOf(id)));
        Assert.StartsWith($"supervision/contractors/{contract.ContractorId}/", KeyOf(register.Id));
        Assert.Equal(Pdf, File.ReadAllBytes(_w.PathOf(KeyOf(letter.Id))));

        var file = await _w.As(Follower, new GetSupervisionAttachmentFileQuery(photo.Id));
        await using (file.Content)
        {
            using var copy = new MemoryStream();
            await file.Content.CopyToAsync(copy);
            Assert.Equal(("موقع.jpg", "image/jpeg", true), (file.FileName, file.ContentType, file.Previewable));
            Assert.Equal(Jpeg, copy.ToArray());
        }
        Assert.Equal(photo.Id, Assert.Single(await Files(SupervisionEntityType.Contract, contract.Id)).Id);

        // مرفق المقاول في سجل المقاول، وغيره في سجل المشروع
        Assert.Contains("أرفق «كتاب.pdf» بالمقاول", (await _w.As(Head, new GetSupervisionContractorLogQuery(contract.ContractorId, 1, 50))).Items.First().Title, StringComparison.Ordinal);
        Assert.Contains("أرفق «موقع.jpg» بالعقد", Assert.Single(_w.LogOf(SupervisionEntityType.Attachment, photo.Id)).Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_type_comes_from_the_content()
    {
        var project = await _w.Open();
        async Task<string> Refused(string name, byte[] data) =>
            (await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Attach(SupervisionEntityType.Project, project.Id, name, data))).Message;

        Assert.Contains("صور HEIC (من هواتف آيفون)", await Refused("IMG_1.HEIC", Heic));
        Assert.Contains("صيغة الملف غير مسموحة", await Refused("كتاب.pdf", [0x4D, 0x5A, 0x90, 0, 3, 0, 0, 0]));   // برنامج باسم PDF
        Assert.Contains("صيغة الملف غير مسموحة", await Refused("page.html", "<html></html>"u8.ToArray()));
        Assert.Contains("غير فارغ", await Refused("كتاب.pdf", []));
        Assert.Empty(await Files(SupervisionEntityType.Project, project.Id));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _w.Attach(SupervisionEntityType.Contract, 999));
    }

    [Fact]
    public async Task Files_follow_the_permissions_of_their_owner()
    {
        _w.AddUser(20, Branch, "عقود فقط", SupervisionPermissions.ViewContracts, SupervisionPermissions.EditContract);
        var project = await _w.Open();
        var contract = await _w.AddContract(project.Id);
        var letter = await _w.Attach(SupervisionEntityType.Project, project.Id);

        // محرر العقود يرفع إلى العقد ولا يرى مرفقات المشروع
        await _w.Attach(SupervisionEntityType.Contract, contract.Id, user: 20);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Attach(SupervisionEntityType.Project, project.Id, user: 20));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Files(SupervisionEntityType.Project, project.Id, 20));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(20, new GetSupervisionAttachmentFileQuery(letter.Id)));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(20, new DeleteSupervisionAttachmentCommand(letter.Id)));

        // من يعرض فقط، وفرع آخر
        Assert.False(Assert.Single(await Files(SupervisionEntityType.Project, project.Id, Follower)).CanDelete);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.Attach(SupervisionEntityType.Project, project.Id, user: Follower));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Files(SupervisionEntityType.Project, project.Id, Stranger));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _w.As(Stranger, new GetSupervisionAttachmentFileQuery(letter.Id)));

        // مشروع مقفل: تُقرأ ولا تتغيّر
        await _w.Sign(contract.Id);
        _w.Change(db => db.SupervisionContracts.Single().Status = SupervisionContractStatus.FinallyAccepted);
        await _w.As(Head, new ChangeSupervisionProjectStatusCommand(project.Id, new SupervisionProjectStatusFormDto { Status = 3 }));
        Assert.False(Assert.Single(await Files(SupervisionEntityType.Project, project.Id)).CanEdit);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.Attach(SupervisionEntityType.Contract, contract.Id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _w.As(Head, new DeleteSupervisionAttachmentCommand(letter.Id)));
    }

    [Fact]
    public async Task A_deleted_file_is_swept_and_a_used_one_stays()
    {
        var project = await _w.Open();
        var kept = await _w.Attach(SupervisionEntityType.Project, project.Id);
        var gone = await _w.Attach(SupervisionEntityType.Project, project.Id);
        var updated = await _w.As(Head, new UpdateSupervisionAttachmentCommand(kept.Id, new SupervisionAttachmentFormDto { Kind = 2, Caption = " واجهة المدرسة " }));
        Assert.Equal(("صورة ميدانية", "واجهة المدرسة"), (updated.KindName, updated.Caption));
        Assert.Equal("النوع: كتاب ← صورة ميدانية\nالشرح: (فارغ) ← واجهة المدرسة", _w.LogOf(SupervisionEntityType.Attachment, kept.Id).Last().Details);

        var (keptPath, gonePath) = (_w.PathOf(KeyOf(kept.Id)), _w.PathOf(KeyOf(gone.Id)));
        await _w.As(Head, new DeleteSupervisionAttachmentCommand(gone.Id));
        foreach (var path in new[] { keptPath, gonePath }) File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddDays(-2));
        await _w.Background(async (IFileStoreSweeper sweeper) => { await sweeper.SweepAsync(default); return 0; });
        Assert.True(File.Exists(keptPath));
        Assert.False(File.Exists(gonePath));
    }
}

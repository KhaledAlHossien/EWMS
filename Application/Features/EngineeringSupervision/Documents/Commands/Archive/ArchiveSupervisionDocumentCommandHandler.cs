using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Documents.Commands.Archive
{
    /// <summary>
    /// أرشفة ورقة بعد رفع صورتها الموقّعة، أو وثيقة اكتملت تواقيعها الإلكترونية وكانت تنقصها صورتها: تُقفل، ويثبت أثرها على العقد
    /// في الحفظ نفسه.
    /// </summary>
    public class ArchiveSupervisionDocumentCommandHandler : IRequestHandler<ArchiveSupervisionDocumentCommand, SupervisionDocumentDto>
    {
        private readonly ISupervisionDocumentService _service;
        private readonly SupervisionDocumentSupport _support;
        private readonly SupervisionDocumentArchiver _archiver;
        private readonly SupervisionKit _kit;

        public ArchiveSupervisionDocumentCommandHandler(ISupervisionDocumentService service, SupervisionDocumentSupport support,
            SupervisionDocumentArchiver archiver, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _archiver = archiver;
            _kit = kit;
        }

        public async Task<SupervisionDocumentDto> Handle(ArchiveSupervisionDocumentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var document = await _support.LoadAsync(request.Id, viewer);
            SupervisionDocumentSupport.EnsureOpen(document);
            SupervisionDocumentSupport.EnsureCanArchive(document, viewer);
            if (SupervisionDocumentRules.ArchiveProblem(await _support.FactsAsync(document)) is string problem) throw new InvalidOperationException(problem);

            var now = DateTime.Now;
            await _archiver.ApplyAsync(document, now);
            await _service.UpdateAsync(document, request.RowVersion);
            await _archiver.AnnounceAsync(document, viewer, now);
            return await _support.HeaderAsync(document.Id, viewer);
        }
    }
}

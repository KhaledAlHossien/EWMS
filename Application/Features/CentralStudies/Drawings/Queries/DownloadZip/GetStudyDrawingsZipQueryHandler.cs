using Application.Common;
using Application.Interfaces.Common;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Queries.DownloadZip
{
    public class GetStudyDrawingsZipQueryHandler : IRequestHandler<GetStudyDrawingsZipQuery, ZipDownload>
    {
        private readonly StudyKit _kit;
        private readonly StudyDrawingsZipSupport _zip;

        public GetStudyDrawingsZipQueryHandler(StudyKit kit, StudyDrawingsZipSupport zip)
        {
            _kit = kit;
            _zip = zip;
        }

        public async Task<ZipDownload> Handle(GetStudyDrawingsZipQuery request, CancellationToken ct)
        {
            var ticket = request.Ticket;
            var viewer = await _kit.ViewerAsync();
            if (ticket.Purpose != DownloadPurposes.StudyDrawingsZip || ticket.UserId != viewer.Id)
                throw new UnauthorizedAccessException("رابط التنزيل لا يخص هذا الملف");
            int? kind = int.TryParse(ticket.Extra, out var k) ? k : null;

            var (project, zip) = await _zip.LoadAsync(ticket.ResourceId, kind, viewer);
            await _kit.LogAsync(project.RequestId, StudyEntityType.Project, project.Id, StudyLogAction.Downloaded,
                kind is int kk ? $"نزّل مخططات {StudyRules.Name((DrawingKind)kk)} مضغوطة" : "نزّل كل مخططات المشروع مضغوطة",
                $"عدد الملفات: {zip.Entries.Count} — {zip.FileName}");
            return zip;
        }
    }
}

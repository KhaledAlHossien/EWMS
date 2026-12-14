using Application.DTOs.Response.Common;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Queries.ZipLink
{
    public class GetStudyDrawingsZipLinkQueryHandler : IRequestHandler<GetStudyDrawingsZipLinkQuery, DownloadLinkDto>
    {
        public const string DownloadPath = "/api/StudyDownloads/DrawingsZip";

        private readonly StudyKit _kit;
        private readonly StudyDrawingsZipSupport _zip;
        private readonly IDownloadTokenService _tokens;

        public GetStudyDrawingsZipLinkQueryHandler(StudyKit kit, StudyDrawingsZipSupport zip, IDownloadTokenService tokens)
        {
            _kit = kit;
            _zip = zip;
            _tokens = tokens;
        }

        public async Task<DownloadLinkDto> Handle(GetStudyDrawingsZipLinkQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var (project, zip) = await _zip.LoadAsync(request.ProjectId, request.Kind, viewer);
            var token = _tokens.Issue(DownloadPurposes.StudyDrawingsZip, project.Id, request.Kind?.ToString());
            return new DownloadLinkDto
            {
                Url = $"{DownloadPath}?token={Uri.EscapeDataString(token.Value)}",
                ExpiresAt = token.ExpiresAt,
                FileName = zip.FileName,
                FileCount = zip.Entries.Count,
                TotalSize = zip.TotalSize
            };
        }
    }
}

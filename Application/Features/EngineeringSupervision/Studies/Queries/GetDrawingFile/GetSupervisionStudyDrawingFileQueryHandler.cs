using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Common;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetDrawingFile
{
    /// <summary>ملف من ملفات المخططات المعروضة في ملف الدراسة فقط: رقم أي مرفق آخر في الدراسات يعود 404</summary>
    public class GetSupervisionStudyDrawingFileQueryHandler : IRequestHandler<GetSupervisionStudyDrawingFileQuery, SupervisionFileDto>
    {
        private readonly IStudyAttachmentService _attachments;
        private readonly IFileStore _files;
        private readonly SupervisionStudySupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionStudyDrawingFileQueryHandler(IStudyAttachmentService attachments, IFileStore files, SupervisionStudySupport support, SupervisionKit kit)
        {
            _attachments = attachments;
            _files = files;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionFileDto> Handle(GetSupervisionStudyDrawingFileQuery request, CancellationToken ct)
        {
            var (studyId, _) = await _support.StudyOfAsync(request.ProjectId, await _kit.ViewerAsync());
            var shown = (await _support.DrawingsAsync(studyId)).SelectMany(d => d.Files).FirstOrDefault(f => f.Id == request.AttachmentId);
            var file = shown == null ? null : await _attachments.GetByIdAsync(shown.Id);
            if (file == null) throw new KeyNotFoundException("الملف غير موجود في مخططات هذه الدراسة");
            return new SupervisionFileDto(file.FileName, file.ContentType, _files.OpenRead(file.StorageKey), shown!.Previewable);
        }
    }
}

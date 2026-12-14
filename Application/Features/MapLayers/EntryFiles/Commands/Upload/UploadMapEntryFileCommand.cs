using Application.DTOs.Request.Common;
using Application.DTOs.Response.MapLayers;
using MediatR;

namespace Application.Features.MapLayers.EntryFiles.Commands.Upload
{
    /// <summary>رفع ملف لحقل «ملفات» — يبقى معلّقاً حتى يُحفظ السجل بمعرّفه في قيمة الحقل</summary>
    public record UploadMapEntryFileCommand(int FieldId, UploadedFileDto File) : IRequest<MapEntryFileDto>;
}

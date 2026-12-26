using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Studies.Queries.GetDrawingFile
{
    /// <summary>AttachmentId = رقم الملف كما في ملف الدراسة (drawings[].files[].id)</summary>
    public record GetSupervisionStudyDrawingFileQuery(int ProjectId, int AttachmentId) : IRequest<SupervisionFileDto>;
}

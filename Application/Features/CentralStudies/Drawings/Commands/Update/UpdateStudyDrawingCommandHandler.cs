using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Drawings.Commands.Update
{
    public class UpdateStudyDrawingCommandHandler : IRequestHandler<UpdateStudyDrawingCommand, StudyDrawingDto>
    {
        private readonly IStudyDrawingService _service;
        private readonly StudyKit _kit;
        private readonly StudyDrawingSupport _support;
        private readonly IStudyAttachmentService _attachments;

        public UpdateStudyDrawingCommandHandler(IStudyDrawingService service, StudyKit kit, StudyDrawingSupport support,
            IStudyAttachmentService attachments)
        {
            _service = service;
            _kit = kit;
            _support = support;
            _attachments = attachments;
        }

        public async Task<StudyDrawingDto> Handle(UpdateStudyDrawingCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var drawing = await _support.LoadAsync(request.Id, viewer);
            StudyDrawingSupport.EnsureOpen(drawing.Project);
            StudyDrawingSupport.EnsureOwnDepartment(viewer, drawing);
            var regional = await _support.IsRegionalAsync(drawing.Project);
            if (StudyDrawingRules.IsLocked(drawing.Status, regional)) throw new InvalidOperationException("المخطط معتمد — لا يُعدَّل");
            await _support.EnsureBasisAsync(drawing.Kind, request.Dto.BasedOnVersionId, drawing.ProjectId);
            var number = request.Dto.DrawingNumber.Trim();
            if (await _service.DrawingNumberExistsAsync(drawing.ProjectId, number, drawing.Id))
                throw new InvalidOperationException("رقم المخطط مستخدم في المشروع");

            drawing.Name = request.Dto.Name.Trim();
            drawing.DrawingNumber = number;
            drawing.DrawingDate = request.Dto.DrawingDate.Date;
            drawing.Description = StudyRules.Clean(request.Dto.Description);
            drawing.BasedOnVersionId = request.Dto.BasedOnVersionId;
            // حالة المعماري تتبع نسخه واعتماداتها؛ غيره يرسله المعدّ للمراجعة، والجغرافي يبقى معتمداً كما ورد
            if (!regional && drawing.Kind != DrawingKind.Architectural && request.Dto.Status is int status)
            {
                var next = (DrawingStatus)status;
                if (StudyDrawingRules.SubmitsForReview(drawing.Kind, regional, drawing.Status, next)
                    && await _attachments.CountForOwnerAsync(StudyEntityType.Drawing, drawing.Id) == 0)
                    throw new InvalidOperationException(StudyDrawingRules.NoFilesForReview);
                drawing.Status = next;
            }
            drawing.UpdatedAt = DateTime.Now;
            await _service.UpdateDrawingAsync(drawing, request.Dto.RowVersion);
            await _support.LogAsync(drawing.ProjectId, StudyEntityType.Drawing, drawing.Id, StudyLogAction.Edited,
                $"عدّل المخطط {drawing.DrawingNumber}", StudyRules.Name(drawing.Status));
            return await _support.DetailAsync(drawing.Id, viewer);
        }
    }
}

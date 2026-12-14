using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Commands.Submit
{
    public class SubmitStudyRequestCommandHandler : IRequestHandler<SubmitStudyRequestCommand, StudyRequestDto>
    {
        private readonly IStudyRequestService _service;
        private readonly StudyKit _kit;
        private readonly StudyRequestSupport _support;

        public SubmitStudyRequestCommandHandler(IStudyRequestService service, StudyKit kit, StudyRequestSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyRequestDto> Handle(SubmitStudyRequestCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            StudyRules.EnsureEditable(entity.Status);
            if (string.IsNullOrWhiteSpace(entity.RequestNumber))
                throw new InvalidOperationException("أكمل رقم طلب الدراسة من الديوان المركزي قبل تسجيل الطلب نهائياً");
            entity.Status = StudyDocumentStatus.Approved;
            entity.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(entity);
            await _kit.LogAsync(entity.Id, StudyEntityType.Request, entity.Id, StudyLogAction.Approved,
                $"سُجّل الطلب {entity.RequestNumber} نهائياً");
            await _kit.NotifyNextStepAsync(StudyEntityType.Request, entity.Id);   // لمن يصدر التكليف
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}

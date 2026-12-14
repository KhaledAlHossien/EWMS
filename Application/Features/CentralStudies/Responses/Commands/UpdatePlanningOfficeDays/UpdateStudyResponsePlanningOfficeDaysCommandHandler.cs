using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Responses.Commands.UpdatePlanningOfficeDays
{
    public class UpdateStudyResponsePlanningOfficeDaysCommandHandler : IRequestHandler<UpdateStudyResponsePlanningOfficeDaysCommand, StudyResponseDto>
    {
        private readonly IStudyResponseService _service;
        private readonly IStudyApprovalService _approvals;
        private readonly StudyKit _kit;
        private readonly StudyResponseSupport _support;

        public UpdateStudyResponsePlanningOfficeDaysCommandHandler(IStudyResponseService service, IStudyApprovalService approvals, StudyKit kit, StudyResponseSupport support)
        {
            _service = service;
            _approvals = approvals;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyResponseDto> Handle(UpdateStudyResponsePlanningOfficeDaysCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            var rows = await _approvals.GetForOwnerAsync(StudyEntityType.Response, entity.Id);
            if (!StudyResponseSupport.CanEditPlanningOfficeDays(viewer, entity, rows))
                throw new InvalidOperationException("مدة مكتب التخطيط توضع بعد توقيع القسم المتابع وقبل توقيع التخطيط");

            var old = entity.PlanningOfficeDays;
            entity.PlanningOfficeDays = request.Dto.PlanningOfficeDays;
            entity.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(entity, request.Dto.RowVersion);
            await _kit.LogAsync(entity.Assignment.RequestId, StudyEntityType.Response, entity.Id, StudyLogAction.Edited,
                $"وضع مدة مكتب التخطيط في إشعار الرد {entity.ResponseNumber}",
                $"{Days(old)} ← {Days(entity.PlanningOfficeDays)}");
            return await _support.DetailAsync(entity.Id, viewer);
        }

        private static string Days(int? days) => days is int d ? $"{d} يوماً" : "بلا مدة";
    }
}

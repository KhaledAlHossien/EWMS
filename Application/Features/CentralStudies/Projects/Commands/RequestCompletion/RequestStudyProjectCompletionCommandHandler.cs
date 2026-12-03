using Application.DTOs.Response;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.RequestCompletion
{
    public class RequestStudyProjectCompletionCommandHandler : IRequestHandler<RequestStudyProjectCompletionCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IStudyApprovalService _approvals;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;

        public RequestStudyProjectCompletionCommandHandler(IStudyProjectService service, IStudyApprovalService approvals, StudyKit kit, StudyProjectSupport support)
        {
            _service = service;
            _approvals = approvals;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(RequestStudyProjectCompletionCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            if (entity.Status != StudyProjectStatus.Running)
                throw new InvalidOperationException("يُطلب اعتماد الإنجاز لمشروع جارٍ فقط");
            if (entity.QualityPhase < StudyQualityPhase.QualityApproved)
                throw new InvalidOperationException("ضبط الجودة خطوة إلزامية — أحِل المشروع إليه، ويُطلب الإنجاز بعد اعتماده ورفع مخطط التنفيذ الزمني");
            if (entity.QualityPhase != StudyQualityPhase.ScheduleUploaded)
                throw new InvalidOperationException("مخطط التنفيذ الزمني خطوة إلزامية — يرفعه التخطيط وإدارة المشاريع ويؤكده، ثم يُطلب الإنجاز");
            if (!StudyRules.ReadyForCompletion(entity.Stages.Select(s => (s.LinkedDocument, s.Status)).ToList()))
                throw new InvalidOperationException(entity.Stages.Any(s => s.LinkedDocument == StudyLinkedDocument.None)
                    ? "أغلق كل مراحل المشروع قبل طلب اعتماد الإنجاز"
                    : "لا مراحل عمل في المشروع — أضف مراحله وأغلقها قبل طلب اعتماد الإنجاز");
            var rows = await _approvals.GetForOwnerAsync(StudyEntityType.Project, entity.Id);
            if (rows.Any(r => r.Decision == StudyDecision.Pending) && rows.All(r => r.Decision != StudyDecision.Rejected))
                throw new InvalidOperationException("طلب اعتماد الإنجاز قيد التوقيع مسبقاً");

            // المركزية: إدارة المشاريع ثم رئيس الفرع؛ الفرع الجغرافي: التنسيق والارتباط ثم رئيس الفرع
            await _kit.ResetApprovalsAsync(StudyEntityType.Project, entity.Id, StudyRules.TrackOf(entity.Request));
            entity.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(entity);

            var requestId = entity.RequestId;
            await _kit.LogAsync(requestId, StudyEntityType.Project, entity.Id, StudyLogAction.Submitted,
                $"طلب اعتماد إنجاز المشروع {entity.Code}");
            await _kit.NotifyNextSignersAsync(ApprovalOwner.Of(entity, requestId));
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}

using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Approvals.Queries.GetByOwner
{
    public class GetStudyApprovalsQueryHandler : IRequestHandler<GetStudyApprovalsQuery, List<StudyApprovalDto>>
    {
        private readonly IStudyApprovalService _service;
        private readonly IStudyProjectService _projects;
        private readonly StudyKit _kit;

        public GetStudyApprovalsQueryHandler(IStudyApprovalService service, IStudyProjectService projects, StudyKit kit)
        {
            _service = service;
            _projects = projects;
            _kit = kit;
        }

        /// <summary>سطور مستند (لمن يرى أي مستند في فرعه)</summary>
        public async Task<List<StudyApprovalDto>> Handle(GetStudyApprovalsQuery request, CancellationToken ct)
        {
            var type = (StudyEntityType)request.OwnerType;
            if (StudyRules.RequiredSigners(type).Count == 0) throw new ArgumentException("هذا النوع لا يُعتمد بالتواقيع");
            var rows = await _service.GetForOwnerAsync(type, request.OwnerId);
            if (rows.Count == 0) return [];
            var row = await _service.GetWithOwnerAsync(rows[0].Id) ?? throw new KeyNotFoundException("المستند غير موجود");
            var owner = ApprovalOwner.Of(row);
            var viewer = await _kit.ViewerAsync();
            StudyRules.EnsureInScope(viewer, owner.BranchId);
            var approvals = await _kit.ApprovalsAsync(owner);
            // تواقيع تسليم المشروع (2026-11-10، كانت «الإنجاز»): للرؤية الكاملة أو من وقّع سطراً أو يملك صلاحية توقيع سطر منها؛ وإلا 403
            if (type == StudyEntityType.Project)
            {
                var project = await _projects.GetByIdAsync(owner.Id) ?? throw new KeyNotFoundException("المشروع غير موجود");
                if (!ProjectScope.For(viewer, project).CanSeeApprovals(viewer, approvals))
                    throw new UnauthorizedAccessException("لا تملك صلاحية عرض تواقيع هذا المشروع");
            }
            // تواقيع الجدول الزمني لتنفيذ المشروع: لمن يرى المخطط أو يوقّع أحد سطورها
            if (type == StudyEntityType.ExecutionSchedule)
            {
                var project = await _projects.GetByIdAsync(owner.Id) ?? throw new KeyNotFoundException("المشروع غير موجود");
                if (!Schedules.StudyScheduleRules.CanView(viewer, project.BranchId, ProjectScope.For(viewer, project).IsFull)
                    && !approvals.Any(a => a.CanDecide || a.SignerUserId == viewer.Id))
                    throw new UnauthorizedAccessException("لا تملك صلاحية عرض تواقيع الجدول الزمني لتنفيذ المشروع لهذا المشروع");
            }
            // اعتماد ضبط الجودة: لصاحب الرؤية الكاملة ولقسم الجودة ولموقّعيه
            if (type == StudyEntityType.QualityApproval)
            {
                var project = await _projects.GetByIdAsync(owner.Id) ?? throw new KeyNotFoundException("المشروع غير موجود");
                if (!ProjectScope.For(viewer, project).IsFull && !(await _kit.PlanAccessAsync(viewer, project)).Quality
                    && !approvals.Any(a => a.CanDecide || a.SignerUserId == viewer.Id))
                    throw new UnauthorizedAccessException("لا تملك صلاحية عرض تواقيع اعتماد ضبط الجودة لهذا المشروع");
            }
            return approvals;
        }
    }
}

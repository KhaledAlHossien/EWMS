using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Approvals;
using Application.Features.CentralStudies.Projects;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Schedules.Commands.Return
{
    /// <summary>
    /// يرفض المستخدم سطره الحالي في تواقيع الجدول الزمني لتنفيذ المشروع بسبب: يعود المشروع إلى الخطوة 3 (بانتظار الجدول الزمني لتنفيذ المشروع)
    /// مع السبب، وتبقى الملفات ليستبدلها التخطيط ثم يؤكد من جديد (فتبدأ التواقيع من أولها). القرار عبر StudyApprovalDecider.
    /// </summary>
    public class ReturnStudyScheduleCommandHandler : IRequestHandler<ReturnStudyScheduleCommand, StudyProjectDto>
    {
        private readonly StudyApprovalDecider _decider;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _projects;
        private readonly StudyScheduleSupport _support;

        public ReturnStudyScheduleCommandHandler(StudyApprovalDecider decider, StudyKit kit, StudyProjectSupport projects, StudyScheduleSupport support)
        {
            _decider = decider;
            _kit = kit;
            _projects = projects;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(ReturnStudyScheduleCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var rowId = await _support.RowToDecideAsync(request.ProjectId, viewer);
            await _decider.DecideAsync(rowId, StudyDecision.Rejected, request.Reason.Trim());
            return await _projects.DetailAsync(request.ProjectId, viewer);
        }
    }
}

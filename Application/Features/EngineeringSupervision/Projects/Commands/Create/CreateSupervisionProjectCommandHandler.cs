using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Organization;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Commands.Create
{
    /// <summary>
    /// فتح مشروع الإشراف عند وصول أمر التنفيذ (رقمه وتاريخه إلزاميان — قرار المستخدم 2026-12-26): من دراسة مسلَّمة تُنسخ هويتها،
    /// أو لمشروع قائم بلا دراسة. مشروع واحد لكل دراسة.
    /// </summary>
    public class CreateSupervisionProjectCommandHandler : IRequestHandler<CreateSupervisionProjectCommand, SupervisionProjectDto>
    {
        private readonly ISupervisionProjectService _service;
        private readonly ISupervisionStudyService _studies;
        private readonly IBranchService _branches;
        private readonly SupervisionProjectSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionProjectCommandHandler(ISupervisionProjectService service, ISupervisionStudyService studies, IBranchService branches,
            SupervisionProjectSupport support, SupervisionKit kit)
        {
            _service = service;
            _studies = studies;
            _branches = branches;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionProjectDto> Handle(CreateSupervisionProjectCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var branchId = SupervisionRules.BranchForNew(viewer, dto.BranchId);
            if (!await _branches.ExistsAsync(branchId)) throw new KeyNotFoundException("الفرع غير موجود");

            var project = new SupervisionProject
            {
                BranchId = branchId,
                Status = SupervisionProjectStatus.Running,
                CreatedByUserId = viewer.Id,
                CreatedAt = DateTime.Now
            };
            var siteId = dto.SiteId;
            if (dto.StudyProjectId is int studyId)
            {
                var opening = await _studies.GetForOpeningAsync(studyId) ?? throw new KeyNotFoundException("مشروع الدراسة غير موجود");
                if (opening.OpenedAsCode != null)
                    throw new InvalidOperationException($"فُتح لهذه الدراسة مشروع إشراف مسبقاً ({opening.OpenedAsCode}) — مشروع واحد لكل دراسة");
                if (opening.Status != StudyProjectStatus.Completed)
                    throw new InvalidOperationException("لم تُسلَّم هذه الدراسة بعد — يُفتح مشروع الإشراف بعد اكتمالها");
                SupervisionProjectSupport.CopyIdentity(opening.Study, project);
                siteId = opening.Study.SiteId ?? siteId;
            }
            else
            {
                await _support.ApplyIdentityAsync(dto, project);
            }
            await _support.EnsureCodeFreeAsync(branchId, project.Code);
            project.ExecutingBranchId = await _support.ExecutingBranchAsync(dto.ExecutingBranchId, branchId);
            project.SiteId = await _support.SiteAsync(siteId);
            project.FollowerUserId = await _support.FollowerAsync(dto.FollowerUserId, branchId);
            SupervisionProjectSupport.ApplyDetails(dto, project);

            await _service.AddAsync(project);
            await _kit.LogAsync(project, SupervisionEntityType.Project, project.Id, SupervisionLogAction.Created,
                project.StudyProjectId != null ? $"فتح مشروع الإشراف من الدراسة V{project.StudyVersion}" : "فتح مشروع إشراف قائم بلا دراسة",
                $"أمر التنفيذ: {project.ExecutionOrderNumber} تاريخ {project.ExecutionOrderDate:yyyy/MM/dd}");
            await _support.NotifyFollowerAsync(project, viewer);
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}

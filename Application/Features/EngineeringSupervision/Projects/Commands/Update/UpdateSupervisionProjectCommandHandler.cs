using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.CentralStudiesBranch;
using Domain.Enums.EngineeringSupervision;
using FluentValidation;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Commands.Update
{
    /// <summary>مشروع الدراسة: هويته مقفلة (وموقعه إن كان للدراسة موقع). المكتمل والملغى لا يُعدَّلان</summary>
    public class UpdateSupervisionProjectCommandHandler : IRequestHandler<UpdateSupervisionProjectCommand, SupervisionProjectDto>
    {
        private readonly ISupervisionProjectService _service;
        private readonly ISupervisionStudyService _studies;
        private readonly SupervisionProjectSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionProjectCommandHandler(ISupervisionProjectService service, ISupervisionStudyService studies,
            SupervisionProjectSupport support, SupervisionKit kit)
        {
            _service = service;
            _studies = studies;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionProjectDto> Handle(UpdateSupervisionProjectCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var project = await _support.LoadAsync(request.Id, viewer);
            SupervisionRules.EnsureOpen(project);
            var before = (await _service.GetDtoAsync(project.Id))!;
            var follower = project.FollowerUserId;

            var siteId = dto.SiteId;
            if (project.StudyProjectId is int studyId)
            {
                siteId = (await _studies.GetForOpeningAsync(studyId))?.Study.SiteId ?? siteId;
            }
            else
            {
                await new SupervisionProjectIdentityValidator().ValidateAndThrowAsync(dto, ct);
                await _support.EnsureCodeFreeAsync(project.BranchId, dto.Code!.Trim(), project.Id);
                await _support.ApplyIdentityAsync(dto, project);
            }
            project.ExecutingBranchId = await _support.ExecutingBranchAsync(dto.ExecutingBranchId, project.BranchId, project.ExecutingBranchId);
            project.SiteId = await _support.SiteAsync(siteId);
            project.FollowerUserId = await _support.FollowerAsync(dto.FollowerUserId, project.BranchId, follower);
            SupervisionProjectSupport.ApplyDetails(dto, project);
            project.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(project, dto.RowVersion);

            var changes = Changes(before, (await _service.GetDtoAsync(project.Id))!);
            if (changes.Any)
                await _kit.LogAsync(project, SupervisionEntityType.Project, project.Id, SupervisionLogAction.Edited, "عدّل بيانات المشروع", changes.Text);
            if (project.FollowerUserId != follower) await _support.NotifyFollowerAsync(project, viewer);
            return await _support.DetailAsync(project.Id, viewer);
        }

        private static SupervisionChanges Changes(SupervisionProjectDto before, SupervisionProjectDto after) => new SupervisionChanges()
            .Add("الكود", before.Code, after.Code)
            .Add("الاسم", before.Name, after.Name)
            .Add("الجهة المالكة", before.OwnerName, after.OwnerName)
            .Add("الجهة الفرعية", before.SubOwnerName, after.SubOwnerName)
            .Add("المحافظة", Application.Common.Governorates.NameOf(before.GovernorateCode), Application.Common.Governorates.NameOf(after.GovernorateCode))
            .Add("المنطقة", before.Area, after.Area)
            .Add("طبيعة المشروع", StudyRules.Name((StudyWorkType)before.WorkType), StudyRules.Name((StudyWorkType)after.WorkType))
            .Add("الفرع التنفيذي", before.ExecutingBranchName, after.ExecutingBranchName)
            .Add("الموقع", before.SiteName, after.SiteName)
            .Add("المتابع", before.FollowerName, after.FollowerName)
            .Add("رقم أمر التنفيذ", before.ExecutionOrderNumber, after.ExecutionOrderNumber)
            .Add("تاريخ أمر التنفيذ", before.ExecutionOrderDate, after.ExecutionOrderDate)
            .Add("رقم العقد مع الجهة المالكة", before.OwnerContractNumber, after.OwnerContractNumber)
            .Add("تاريخ العقد مع الجهة المالكة", before.OwnerContractDate, after.OwnerContractDate)
            .AddLong("الملاحظات", before.Notes, after.Notes);
    }
}

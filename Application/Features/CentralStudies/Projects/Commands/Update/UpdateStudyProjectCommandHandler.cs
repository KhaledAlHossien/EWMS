using Application.DTOs.Response;
using Application.Interfaces;
using Domain.Entities.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Projects.Commands.Update
{
    public class UpdateStudyProjectCommandHandler : IRequestHandler<UpdateStudyProjectCommand, StudyProjectDto>
    {
        private readonly IStudyProjectService _service;
        private readonly IUserService _users;
        private readonly StudyKit _kit;
        private readonly StudyProjectSupport _support;

        public UpdateStudyProjectCommandHandler(IStudyProjectService service, IUserService users, StudyKit kit, StudyProjectSupport support)
        {
            _service = service;
            _users = users;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyProjectDto> Handle(UpdateStudyProjectCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            StudyProjectSupport.EnsureOpen(entity);
            if (request.Dto.ManagerUserId is int managerId && managerId != entity.ManagerUserId)
            {
                // مشروع الفرع الجغرافي يديره رئيس قسم التنسيق والارتباط؛ مشروع المركزية أي موظف نشط في فرع الدراسة
                if (StudyRules.TrackOf(entity.Request) == StudyTrack.Coordination)
                    await _support.CoordinationManagerAsync(entity.BranchId, managerId, viewer);
                else
                    StudyRules.EnsureBranchEmployee(await _users.GetByIdAsync(managerId), entity.BranchId, "مدير المشروع");
                entity.ManagerUserId = managerId;
            }
            // المدير الخارجي يُستبدل دائماً بما يُرسل (الفراغ يمسحه)، ولا يمسّ أمر البدء
            var (oldName, oldParty) = (entity.ExternalManagerName, entity.ExternalManagerParty);
            (entity.ExternalManagerName, entity.ExternalManagerParty) =
                StudyRules.ExternalManager(request.Dto.ExternalManagerName, request.Dto.ExternalManagerParty);
            var externalChange = StudyRules.ExternalManagerChange(oldName, oldParty, entity.ExternalManagerName, entity.ExternalManagerParty);
            entity.Name = request.Dto.Name.Trim();
            entity.PlannedStartDate = request.Dto.PlannedStartDate.Date;
            entity.PlannedEndDate = request.Dto.PlannedEndDate.Date;
            entity.ActualStartDate = request.Dto.ActualStartDate?.Date ?? entity.ActualStartDate;
            if (request.Dto.Status is int status) entity.Status = (StudyProjectStatus)status;
            entity.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(entity, request.Dto.RowVersion);
            await _kit.LogAsync(entity.RequestId, StudyEntityType.Project, entity.Id, StudyLogAction.Edited,
                $"عدّل المشروع {entity.Code}",
                $"الحالة: {StudyRules.Name(entity.Status)}" + (externalChange == null ? string.Empty : "\n" + externalChange));
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}

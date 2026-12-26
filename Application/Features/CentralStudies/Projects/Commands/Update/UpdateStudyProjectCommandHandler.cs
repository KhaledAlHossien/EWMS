using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Domain.Enums.CentralStudiesBranch;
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
            // المدير: موظف (يُمسح الاسم) أو اسم من خارج النظام (يُمسح الموظف)؛ الاثنان فارغان = بلا تغيير. لا يمسّ أمر البدء
            var (oldManager, oldName) = (entity.ManagerUserId, entity.ExternalManagerName);
            var oldStatus = entity.Status;
            string? employeeName = null;
            var (managerId, outsideName) = StudyRules.ManagerChoice(request.Dto.ManagerUserId, request.Dto.ExternalManagerName);
            if (managerId != null && outsideName != null) throw new InvalidOperationException(StudyRules.ManagerBoth);
            if (managerId is int id)
            {
                var employee = await _users.GetByIdAsync(id);
                if (id != entity.ManagerUserId)
                {
                    // مشروع الفرع الجغرافي يديره رئيس قسم التنسيق والارتباط؛ مشروع المركزية أي موظف نشط في فرع الدراسة
                    if (StudyRules.TrackOf(entity.Request) == StudyTrack.Coordination)
                        await _support.CoordinationManagerAsync(entity.BranchId, id, viewer);
                    else
                        StudyRules.EnsureBranchEmployee(employee, entity.BranchId, "منسق المشروع");
                }
                (entity.ManagerUserId, entity.ExternalManagerName, employeeName) = (id, null, employee?.FullName);
            }
            else if (outsideName != null)
                (entity.ManagerUserId, entity.ExternalManagerName) = (null, outsideName);
            var externalChange = StudyRules.ManagerChange(oldManager, oldName, entity.ManagerUserId, entity.ExternalManagerName, employeeName);
            entity.Name = request.Dto.Name.Trim();
            entity.PlannedStartDate = request.Dto.PlannedStartDate.Date;
            // تاريخ نهاية جديد = تذكيرا اقتراب النهاية من جديد (14 ثم 3 أيام)
            if (entity.PlannedEndDate.Date != request.Dto.PlannedEndDate.Date) entity.EndIn14NotifiedAt = entity.EndIn3NotifiedAt = null;
            entity.PlannedEndDate = request.Dto.PlannedEndDate.Date;
            entity.ActualStartDate = request.Dto.ActualStartDate?.Date ?? entity.ActualStartDate;
            if (request.Dto.Status is int status) entity.Status = (StudyProjectStatus)status;
            entity.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(entity, request.Dto.RowVersion);
            await _kit.LogAsync(entity.RequestId, StudyEntityType.Project, entity.Id, StudyLogAction.Edited,
                $"عدّل المشروع {entity.Code}",
                $"الحالة: {StudyRules.Name(entity.Status)}" + (externalChange == null ? string.Empty : "\n" + externalChange));
            // المتابعة: تغيّر الحالة (إيقاف/استئناف) أو منسق المشروع فقط، لا تعديل الاسم والتواريخ
            if (entity.Status != oldStatus)
                await _kit.NotifyProjectFollowersAsync(entity, "تغيّرت حالة مشروع دراسات",
                    $"{StudyRules.Name(oldStatus)} ← {StudyRules.Name(entity.Status)}");
            if (externalChange != null)
                await _kit.NotifyProjectFollowersAsync(entity, "تغيّر منسق مشروع دراسات", externalChange);
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}

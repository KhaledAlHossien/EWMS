using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Commands.Create
{
    /// <summary>طلب تعاقد (مسودة) لمشروع مفتوح؛ ما لم يُرسل من حدود وشروط ومعايير يُؤخذ من إعدادات الفرع وبطاقاته</summary>
    public class CreateSupervisionTenderCommandHandler : IRequestHandler<CreateSupervisionTenderCommand, SupervisionTenderDto>
    {
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionTenderNotices _notices;
        private readonly SupervisionTenderSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionTenderCommandHandler(SupervisionProjectSupport projects, SupervisionTenderNotices notices, SupervisionTenderSupport support, SupervisionKit kit)
        {
            _projects = projects;
            _notices = notices;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionTenderDto> Handle(CreateSupervisionTenderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _projects.LoadAsync(request.Dto.ProjectId, viewer);
            SupervisionRules.EnsureOpen(project);
            var tender = SupervisionTenderSupport.New(project, viewer);
            await _support.ApplyAsync(request.Dto, tender, viewer);
            await _support.AddAsync(tender);
            await _support.LogAsync(tender, SupervisionLogAction.Created, "أضاف", $"المسار: {SupervisionRules.Name(tender.Path)}\nالجهة الطالبة: {tender.RequestingParty}");
            await _notices.StepAsync(tender, [viewer.Id], "طلب تعاقد جديد", "ينتظر استكماله واعتماده للإعلان", tender.CreatedAt, SupervisionPermissions.ApproveTender);
            return await _support.DetailAsync(tender.Id, viewer);
        }
    }
}

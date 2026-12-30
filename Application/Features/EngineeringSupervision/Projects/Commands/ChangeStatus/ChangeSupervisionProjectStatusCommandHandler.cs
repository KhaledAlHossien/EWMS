using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus
{
    /// <summary>
    /// تعليق أو إكمال أو إلغاء أو إعادة إلى جارٍ (SupervisionRules.CanMove). السبب يُحفظ في سجل النشاط ومنه يُعرض في المشروع.
    /// الإكمال يمنعه عقد لم ينتهِ أمره أو كفالة محجوزة أو ألا يكون في المشروع عقد نُفّذ، والإلغاء يمنعه عقد لم ينتهِ أمره.
    /// </summary>
    public class ChangeSupervisionProjectStatusCommandHandler : IRequestHandler<ChangeSupervisionProjectStatusCommand, SupervisionProjectDto>
    {
        private readonly ISupervisionProjectService _service;
        private readonly SupervisionProjectSupport _support;
        private readonly SupervisionKit _kit;

        public ChangeSupervisionProjectStatusCommandHandler(ISupervisionProjectService service, SupervisionProjectSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionProjectDto> Handle(ChangeSupervisionProjectStatusCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadAsync(request.Id, viewer);
            var from = project.Status;
            var to = (SupervisionProjectStatus)request.Dto.Status;
            var reason = SupervisionRules.Clean(request.Dto.Reason);
            if (from == to) throw new InvalidOperationException($"المشروع {SupervisionRules.Name(to)} أصلاً");
            if (!SupervisionRules.CanMove(from, to))
                throw new InvalidOperationException($"لا يُنقل المشروع من «{SupervisionRules.Name(from)}» إلى «{SupervisionRules.Name(to)}» — أعده إلى «جارٍ» أولاً");
            if (reason == null && SupervisionRules.NeedsReason(from, to)) throw new InvalidOperationException("اكتب سبب تغيير الحالة");
            var counts = (await _service.GetDtoAsync(project.Id))!;
            if (SupervisionRules.MoveProblem(to, counts.OpenTendersCount, counts.OpenContractsCount, counts.ExecutedContractsCount, counts.HeldGuaranteesCount) is string problem)
                throw new InvalidOperationException(problem);

            project.Status = to;
            project.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(project, request.Dto.RowVersion);
            await _kit.LogAsync(project, SupervisionEntityType.Project, project.Id, SupervisionLogAction.StatusChanged, Title(from, to), reason);
            return await _support.DetailAsync(project.Id, viewer);
        }

        private static string Title(SupervisionProjectStatus from, SupervisionProjectStatus to) => to switch
        {
            SupervisionProjectStatus.Suspended => "علّق المشروع",
            SupervisionProjectStatus.Completed => "أكمل المشروع",
            SupervisionProjectStatus.Cancelled => "ألغى المشروع",
            _ => SupervisionRules.IsOpen(from) ? "استأنف المشروع" : $"أعاد فتح المشروع بعد أن كان {SupervisionRules.Name(from)}"
        };
    }
}

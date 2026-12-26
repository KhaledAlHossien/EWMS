using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Commands.Create
{
    /// <summary>عقد قيد الإعداد (للمشروع الواحد عدة عقود). الشروط من إعدادات الفرع ما لم تُرسل، وتغيير الإعدادات بعده لا يمسه</summary>
    public class CreateSupervisionContractCommandHandler : IRequestHandler<CreateSupervisionContractCommand, SupervisionContractDto>
    {
        private readonly ISupervisionContractService _service;
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionContractCommandHandler(ISupervisionContractService service, SupervisionProjectSupport projects,
            SupervisionContractSupport support, SupervisionKit kit)
        {
            _service = service;
            _projects = projects;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractDto> Handle(CreateSupervisionContractCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var dto = request.Dto;
            var project = await _projects.LoadAsync(dto.ProjectId, viewer);
            SupervisionRules.EnsureOpen(project);

            var contract = new SupervisionContract
            {
                ProjectId = project.Id,
                ContractorId = await _support.EligibleContractorAsync(dto.ContractorId),
                Status = SupervisionContractStatus.Preparing,
                CreatedByUserId = viewer.Id,
                CreatedAt = DateTime.Now
            };
            SupervisionRules.CopyTerms(dto.Terms ?? (ISupervisionTerms)await _kit.SettingsAsync(project.BranchId), contract);
            await _support.ApplyAsync(dto, contract);
            await _service.AddAsync(contract);

            var detail = await _support.DetailAsync(contract.Id, viewer);
            await _kit.LogAsync(project, SupervisionEntityType.Contract, contract.Id, SupervisionLogAction.Created,
                $"أضاف العقد {SupervisionContractSupport.Label(contract)}",
                $"المقاول: {detail.ContractorName}\nالقيمة: {SupervisionChanges.Number(detail.Value)} {detail.CurrencyName}\nالبنود: {detail.ItemsCount}");
            return detail;
        }
    }
}

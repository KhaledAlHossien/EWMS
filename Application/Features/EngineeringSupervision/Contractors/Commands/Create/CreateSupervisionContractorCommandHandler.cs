using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.Create
{
    public class CreateSupervisionContractorCommandHandler : IRequestHandler<CreateSupervisionContractorCommand, SupervisionContractorDto>
    {
        private readonly ISupervisionContractorService _service;
        private readonly SupervisionContractorSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionContractorCommandHandler(ISupervisionContractorService service, SupervisionContractorSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractorDto> Handle(CreateSupervisionContractorCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            await _support.EnsureUniqueAsync(request.Dto);
            var entity = new SupervisionContractor
            {
                Status = SupervisionContractorStatus.Active,
                CreatedByUserId = viewer.Id,
                CreatedAt = DateTime.Now
            };
            SupervisionContractorSupport.Apply(request.Dto, entity);
            await _service.AddAsync(entity);
            await _kit.LogAsync(viewer.User.BranchId, null, SupervisionEntityType.Contractor, entity.Id, SupervisionLogAction.Created,
                $"أضاف {SupervisionRules.Name(entity.Kind)}: {entity.Name}");
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}

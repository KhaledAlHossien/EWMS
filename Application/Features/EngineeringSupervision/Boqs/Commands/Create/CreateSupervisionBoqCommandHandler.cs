using Application.DTOs.Response.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Commands.Create
{
    public class CreateSupervisionBoqCommandHandler : IRequestHandler<CreateSupervisionBoqCommand, SupervisionBoqDto>
    {
        private readonly SupervisionBoqSupport _support;
        private readonly SupervisionKit _kit;

        public CreateSupervisionBoqCommandHandler(SupervisionBoqSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionBoqDto> Handle(CreateSupervisionBoqCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.OpenProjectAsync(request.ProjectId, viewer);
            var boq = await _support.AddVersionAsync(project, viewer, (SupervisionCurrency)request.Dto.Currency, null, request.Dto.Items);
            return await _support.DetailAsync(await _support.LoadAsync(boq.Id, viewer), viewer);
        }
    }
}

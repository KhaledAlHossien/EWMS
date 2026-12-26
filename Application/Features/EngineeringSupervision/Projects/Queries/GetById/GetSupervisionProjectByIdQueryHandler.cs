using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Projects.Queries.GetById
{
    public class GetSupervisionProjectByIdQueryHandler : IRequestHandler<GetSupervisionProjectByIdQuery, SupervisionProjectDto>
    {
        private readonly SupervisionProjectSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionProjectByIdQueryHandler(SupervisionProjectSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionProjectDto> Handle(GetSupervisionProjectByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var project = await _support.LoadAsync(request.Id, viewer);
            return await _support.DetailAsync(project.Id, viewer);
        }
    }
}

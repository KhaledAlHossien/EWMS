using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Queries.GetById
{
    public class GetSupervisionBoqByIdQueryHandler : IRequestHandler<GetSupervisionBoqByIdQuery, SupervisionBoqDto>
    {
        private readonly SupervisionBoqSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionBoqByIdQueryHandler(SupervisionBoqSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionBoqDto> Handle(GetSupervisionBoqByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            return await _support.DetailAsync(await _support.LoadAsync(request.Id, viewer), viewer);
        }
    }
}

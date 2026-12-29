using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Bids.Queries.GetById
{
    /// <summary>العرض بعلاماته وبطاقة متطلباته وأسعار بنوده (قائمة عروض العملية في تفاصيلها)</summary>
    public class GetSupervisionBidByIdQueryHandler : IRequestHandler<GetSupervisionBidByIdQuery, SupervisionBidDto>
    {
        private readonly SupervisionBidSupport _support;
        private readonly SupervisionKit _kit;

        public GetSupervisionBidByIdQueryHandler(SupervisionBidSupport support, SupervisionKit kit)
        {
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionBidDto> Handle(GetSupervisionBidByIdQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var bid = await _support.LoadAsync(request.Id, viewer);
            return await _support.DetailAsync(bid.TenderId, bid.Id, viewer);
        }
    }
}

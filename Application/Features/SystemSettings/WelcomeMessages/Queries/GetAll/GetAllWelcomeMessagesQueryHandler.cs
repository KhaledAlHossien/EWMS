using Application.DTOs.Response.SystemSettings;
using Application.Interfaces.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Queries.GetAll
{
    public class GetAllWelcomeMessagesQueryHandler : IRequestHandler<GetAllWelcomeMessagesQuery, List<WelcomeMessageResponseDto>>
    {
        private readonly IWelcomeMessageService _service;

        public GetAllWelcomeMessagesQueryHandler(IWelcomeMessageService service)
        {
            _service = service;
        }

        public async Task<List<WelcomeMessageResponseDto>> Handle(GetAllWelcomeMessagesQuery request, CancellationToken ct) =>
            (await _service.GetAllAsync(request.Period, request.Category, request.IsActive)).Select(WelcomeMessageSupport.ToDto).ToList();
    }
}

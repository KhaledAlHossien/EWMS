using Application.DTOs.Response.SystemSettings;
using Application.Interfaces.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Queries.GetById
{
    public class GetWelcomeMessageByIdQueryHandler : IRequestHandler<GetWelcomeMessageByIdQuery, WelcomeMessageResponseDto>
    {
        private readonly IWelcomeMessageService _service;

        public GetWelcomeMessageByIdQueryHandler(IWelcomeMessageService service)
        {
            _service = service;
        }

        public async Task<WelcomeMessageResponseDto> Handle(GetWelcomeMessageByIdQuery request, CancellationToken ct) =>
            WelcomeMessageSupport.ToDto(await _service.GetByIdAsync(request.Id)
                ?? throw new KeyNotFoundException(WelcomeMessageSupport.NotFound));
    }
}

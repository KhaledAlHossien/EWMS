using Application.DTOs.Response;
using Application.Interfaces;
using Domain.Entities;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Create
{
    public class CreateWelcomeMessageCommandHandler : IRequestHandler<CreateWelcomeMessageCommand, WelcomeMessageResponseDto>
    {
        private readonly IWelcomeMessageService _service;

        public CreateWelcomeMessageCommandHandler(IWelcomeMessageService service)
        {
            _service = service;
        }

        public async Task<WelcomeMessageResponseDto> Handle(CreateWelcomeMessageCommand request, CancellationToken ct)
        {
            var message = new WelcomeMessage
            {
                Title = request.Dto.Title?.Trim() ?? string.Empty,
                Message = request.Dto.Message.Trim(),
                IsActive = request.Dto.IsActive,
                CreatedAt = DateTime.UtcNow
            };
            await _service.AddAsync(message);
            return WelcomeMessageSupport.ToDto(message);
        }
    }
}

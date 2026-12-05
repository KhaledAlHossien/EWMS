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
            // ما يضيفه المسؤول ليس من مكتبة النظام (IsSystem = false) فيُحذف عادياً
            var message = new WelcomeMessage { CreatedAt = DateTime.UtcNow };
            WelcomeMessageSupport.Apply(message, request.Dto, isNew: true);
            await _service.AddAsync(message);
            return WelcomeMessageSupport.ToDto(message);
        }
    }
}

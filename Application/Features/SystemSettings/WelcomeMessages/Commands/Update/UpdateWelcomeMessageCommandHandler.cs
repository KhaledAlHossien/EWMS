using Application.DTOs.Response;
using Application.Interfaces;
using Domain.Entities;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Update
{
    public class UpdateWelcomeMessageCommandHandler : IRequestHandler<UpdateWelcomeMessageCommand, WelcomeMessageResponseDto>
    {
        private readonly IWelcomeMessageService _service;

        public UpdateWelcomeMessageCommandHandler(IWelcomeMessageService service)
        {
            _service = service;
        }

        /// <summary>تعديل العنوان والنص والتفعيل معاً (التعطيل يبقيها محفوظة ولا تُختار عند الدخول)</summary>
        public async Task<WelcomeMessageResponseDto> Handle(UpdateWelcomeMessageCommand request, CancellationToken ct)
        {
            var message = await LoadAsync(request.Id);
            message.Title = request.Dto.Title?.Trim() ?? string.Empty;
            message.Message = request.Dto.Message.Trim();
            message.IsActive = request.Dto.IsActive;
            message.UpdatedAt = DateTime.UtcNow;
            await _service.UpdateAsync(message);
            return WelcomeMessageSupport.ToDto(message);
        }

        private async Task<WelcomeMessage> LoadAsync(int id) =>
            await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException(WelcomeMessageSupport.NotFound);
    }
}

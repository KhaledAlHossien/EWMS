using Application.DTOs.Response.SystemSettings;
using Application.Interfaces.SystemSettings;
using Domain.Entities.SystemSettings;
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

        /// <summary>تعديل الرسالة (رسائل مكتبة النظام تُعدَّل وتُعطَّل أيضاً؛ التعطيل يبقيها محفوظة ولا تُعرض)</summary>
        public async Task<WelcomeMessageResponseDto> Handle(UpdateWelcomeMessageCommand request, CancellationToken ct)
        {
            var message = await LoadAsync(request.Id);
            WelcomeMessageSupport.Apply(message, request.Dto, isNew: false);
            message.UpdatedAt = DateTime.UtcNow;
            await _service.UpdateAsync(message);
            return WelcomeMessageSupport.ToDto(message);
        }

        private async Task<WelcomeMessage> LoadAsync(int id) =>
            await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException(WelcomeMessageSupport.NotFound);
    }
}

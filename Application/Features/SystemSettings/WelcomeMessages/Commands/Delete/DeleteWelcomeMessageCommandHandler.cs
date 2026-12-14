using Application.Interfaces.SystemSettings;
using Domain.Entities.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Delete
{
    public class DeleteWelcomeMessageCommandHandler : IRequestHandler<DeleteWelcomeMessageCommand, Unit>
    {
        private readonly IWelcomeMessageService _service;

        public DeleteWelcomeMessageCommandHandler(IWelcomeMessageService service)
        {
            _service = service;
        }

        // لا شيء يشير إلى الرسالة (تُعرض ولا تُحفظ) فتُحذف مباشرة، إلا رسائل مكتبة النظام: تُعطَّل بدل الحذف
        public async Task<Unit> Handle(DeleteWelcomeMessageCommand request, CancellationToken ct)
        {
            var message = await LoadAsync(request.Id);
            if (message.IsSystem)
                throw new InvalidOperationException(WelcomeMessageSupport.SystemMessageDelete);
            await _service.DeleteAsync(message);
            return Unit.Value;
        }

        private async Task<WelcomeMessage> LoadAsync(int id) =>
            await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException(WelcomeMessageSupport.NotFound);
    }
}

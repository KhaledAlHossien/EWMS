using Application.Interfaces;
using Domain.Entities;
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

        // لا شيء يشير إلى الرسالة (تُعرض عند الدخول ولا تُحفظ) فتُحذف مباشرة
        public async Task<Unit> Handle(DeleteWelcomeMessageCommand request, CancellationToken ct)
        {
            await _service.DeleteAsync(await LoadAsync(request.Id));
            return Unit.Value;
        }

        private async Task<WelcomeMessage> LoadAsync(int id) =>
            await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException(WelcomeMessageSupport.NotFound);
    }
}

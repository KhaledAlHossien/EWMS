using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Delete
{
    public record DeleteWelcomeMessageCommand(int Id) : IRequest<Unit>;
}

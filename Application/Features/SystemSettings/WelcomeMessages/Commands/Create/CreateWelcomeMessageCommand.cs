using Application.DTOs.Request;
using Application.DTOs.Response;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Create
{
    public record CreateWelcomeMessageCommand(WelcomeMessageRequestDto Dto) : IRequest<WelcomeMessageResponseDto>;
}

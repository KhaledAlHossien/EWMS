using Application.DTOs.Request.SystemSettings;
using Application.DTOs.Response.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Create
{
    public record CreateWelcomeMessageCommand(WelcomeMessageRequestDto Dto) : IRequest<WelcomeMessageResponseDto>;
}

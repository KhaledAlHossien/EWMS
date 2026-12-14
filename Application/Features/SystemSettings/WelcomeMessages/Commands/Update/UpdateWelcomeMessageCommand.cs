using Application.DTOs.Request.SystemSettings;
using Application.DTOs.Response.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Update
{
    public record UpdateWelcomeMessageCommand(int Id, WelcomeMessageRequestDto Dto) : IRequest<WelcomeMessageResponseDto>;
}

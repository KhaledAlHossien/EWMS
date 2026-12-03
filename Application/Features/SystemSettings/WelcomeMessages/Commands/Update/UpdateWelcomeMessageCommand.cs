using Application.DTOs.Request;
using Application.DTOs.Response;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Commands.Update
{
    public record UpdateWelcomeMessageCommand(int Id, WelcomeMessageRequestDto Dto) : IRequest<WelcomeMessageResponseDto>;
}

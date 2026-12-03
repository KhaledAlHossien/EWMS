using Application.DTOs.Response;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Queries.GetAll
{
    public record GetAllWelcomeMessagesQuery : IRequest<List<WelcomeMessageResponseDto>>;
}

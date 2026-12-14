using Application.DTOs.Response.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Queries.GetById
{
    public record GetWelcomeMessageByIdQuery(int Id) : IRequest<WelcomeMessageResponseDto>;
}

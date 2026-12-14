using Application.DTOs.Response.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Queries.Today
{
    /// <summary>رسائل اليوم المفعّلة للمستخدم الحالي (أي مستخدم مسجّل)</summary>
    public record GetTodayWelcomeMessagesQuery : IRequest<List<TodayWelcomeMessageDto>>;
}

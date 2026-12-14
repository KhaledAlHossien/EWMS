using Application.DTOs.Response.SystemSettings;
using Domain.Enums.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.WelcomeMessages.Queries.GetAll
{
    /// <summary>كل الرسائل مع فلاتر اختيارية (الفترة، التصنيف، التفعيل)</summary>
    public record GetAllWelcomeMessagesQuery(WorkdayPeriod? Period = null, WelcomeMessageCategory? Category = null, bool? IsActive = null) : IRequest<List<WelcomeMessageResponseDto>>;
}

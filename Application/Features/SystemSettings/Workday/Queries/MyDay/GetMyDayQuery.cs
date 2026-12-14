using Application.DTOs.Response.SystemSettings;
using MediatR;

namespace Application.Features.SystemSettings.Workday.Queries.MyDay
{
    /// <summary>«يومي» للمستخدم الحالي: يوم عمل أم عطلة، رمضان، العطلة القادمة، العودة من إجازة، وأرقام مهامه</summary>
    public record GetMyDayQuery : IRequest<MyDayDto>;
}

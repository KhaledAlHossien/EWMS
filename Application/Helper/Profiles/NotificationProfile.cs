using Application.DTOs.Response.Notifications;
using AutoMapper;
using Domain.Entities.Notifications;

namespace Application.Helper.Profiles
{
    public class NotificationProfile : Profile
    {
        public NotificationProfile()
        {
            CreateMap<Notification, NotificationResponseDto>()
                .ForMember(d => d.Type, o => o.MapFrom(s => s.Type.ToString()));
        }
    }
}

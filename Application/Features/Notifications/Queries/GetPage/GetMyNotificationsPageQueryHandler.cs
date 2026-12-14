using Application.DTOs.Response.Common;
using Application.DTOs.Response.Notifications;
using Application.Interfaces.Identity;
using Application.Interfaces.Notifications;
using AutoMapper;
using MediatR;

namespace Application.Features.Notifications.Queries.GetPage
{
    public class GetMyNotificationsPageQueryHandler : IRequestHandler<GetMyNotificationsPageQuery, PagedResultDto<NotificationResponseDto>>
    {
        private readonly INotificationService _notificationService;
        private readonly IUserService _userService;
        private readonly IMapper _mapper;

        public GetMyNotificationsPageQueryHandler(INotificationService notificationService, IUserService userService, IMapper mapper)
        {
            _notificationService = notificationService;
            _userService = userService;
            _mapper = mapper;
        }

        public async Task<PagedResultDto<NotificationResponseDto>> Handle(GetMyNotificationsPageQuery request, CancellationToken ct)
        {
            var page = Math.Max(1, request.Page);
            var size = Math.Clamp(request.PageSize, 1, MaxPageSize);
            var (items, total) = await _notificationService.GetPageByUserIdAsync(_userService.UserId, request.UnreadOnly, page, size);
            return new PagedResultDto<NotificationResponseDto>
            {
                Items = _mapper.Map<List<NotificationResponseDto>>(items),
                TotalCount = total,
                Page = page,
                PageSize = size
            };
        }

        public const int MaxPageSize = 100;
    }
}

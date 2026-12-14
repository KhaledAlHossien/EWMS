using Application.Common;
using Application.DTOs.Response.Dashboard;
using Application.Features.CentralStudies;
using Application.Interfaces.Dashboard;
using Application.Interfaces.Identity;
using MediatR;

namespace Application.Features.Dashboard.Queries.GetStudies
{
    public class GetStudyDashboardQueryHandler : IRequestHandler<GetStudyDashboardQuery, StudyDashboardDto>
    {
        private readonly IDashboardService _dashboardService;
        private readonly IUserService _userService;
        private readonly IUserPermissionService _permissions;

        public GetStudyDashboardQueryHandler(IDashboardService dashboardService, IUserService userService, IUserPermissionService permissions)
        {
            _dashboardService = dashboardService;
            _userService = userService;
            _permissions = permissions;
        }

        public async Task<StudyDashboardDto> Handle(GetStudyDashboardQuery request, CancellationToken ct)
        {
            var viewer = await Viewer.CurrentAsync(_userService, _permissions);
            return await _dashboardService.GetStudiesAsync(StudyRules.BranchLimit(viewer), ct);
        }
    }
}

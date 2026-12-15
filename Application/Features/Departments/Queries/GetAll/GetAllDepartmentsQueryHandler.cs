using Application.Common;
using Application.DTOs.Response.Organization;
using Application.Interfaces.Identity;
using Application.Interfaces.Organization;
using AutoMapper;
using MediatR;

namespace Application.Features.Departments.Queries.GetAll
{
    public class GetAllDepartmentsQueryHandler
        : IRequestHandler<GetAllDepartmentsQuery, List<DepartmentResponseDto>>
    {
        private readonly IDepartmentService _departmentService;
        private readonly IUserService _users;
        private readonly IUserPermissionService _permissions;
        private readonly IMapper _mapper;

        public GetAllDepartmentsQueryHandler(IDepartmentService departmentService, IMapper mapper, IUserService users, IUserPermissionService permissions)
        {
            _departmentService = departmentService;
            _mapper = mapper;
            _users = users;
            _permissions = permissions;
        }

        public async Task<List<DepartmentResponseDto>> Handle(
            GetAllDepartmentsQuery request,
            CancellationToken cancellationToken)
        {
            var kinds = DepartmentKinds.ParseFilter(request.Kinds);
            var viewer = await Viewer.CurrentAsync(_users, _permissions);
            var branch = StructureScope.BranchOf(viewer);
            var departments = (await _departmentService.GetAllAsync())
                .Where(d => branch == null || d.BranchId == branch)
                .Where(d => DepartmentKinds.Matches(d.Kind, kinds))
                .ToList();
            return _mapper.Map<List<DepartmentResponseDto>>(departments);
        }
    }
}

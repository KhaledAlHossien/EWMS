using Application.Common;
using Application.DTOs.Response.Identity;
using Application.Interfaces.Identity;
using AutoMapper;
using Domain.Entities.Identity;
using MediatR;

namespace Application.Features.Roles.Commands.Create
{
    public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, RoleResponseDto>
    {
        private readonly IRoleService _roleService;
        private readonly IPermissionService _permissionService;
        private readonly IRolePermissionService _rolePermissionService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IUserPermissionService _permissions;
        private readonly IMapper _mapper;

        public CreateRoleCommandHandler(
            IRoleService roleService,
            IPermissionService permissionService,
            IRolePermissionService rolePermissionService,
            ICurrentUserService currentUserService,
            IUserPermissionService permissions,
            IMapper mapper)
        {
            _roleService = roleService;
            _permissionService = permissionService;
            _rolePermissionService = rolePermissionService;
            _currentUserService = currentUserService;
            _permissions = permissions;
            _mapper = mapper;
        }

        public async Task<RoleResponseDto> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
        {
            if (await _roleService.ExistsAsync(request.RoleDto.Name))
                throw new InvalidOperationException("يوجد دور بنفس الاسم مسبقاً");

            var isSuperAdmin = OrganizationRole.IsSystemAdmin(await _currentUserService.GetUserAsync());
            if (!isSuperAdmin
                && request.RoleDto.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("فقط SuperAdmin يمكنه إنشاء دور SuperAdmin");

            await EnsureCanGrantPermissions(request.RoleDto.PermissionIds, new HashSet<string>());

            var role = new Role { Name = request.RoleDto.Name };
            await _roleService.AddAsync(role);

            var rolePermissions = request.RoleDto.PermissionIds.Distinct().Select(permissionId => new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permissionId
            });

            await _rolePermissionService.AddRangeAsync(rolePermissions);

            return await BuildResponse(role);
        }

        /// <summary>
        /// كل صلاحية موجودة، ومن ليس مدير النظام لا يمنح صلاحيات إدارة الفروع، ولا صلاحية لا يملكها هو
        /// (إلا ما كان في الدور قبل التعديل: alreadyInRole) — PermissionGrantRules.
        /// </summary>
        private async Task EnsureCanGrantPermissions(IEnumerable<int> permissionIds, IReadOnlySet<string> alreadyInRole)
        {
            var names = new List<string>();
            foreach (var permissionId in permissionIds.Distinct())
            {
                var permission = await _permissionService.GetByIdAsync(permissionId)
                    ?? throw new KeyNotFoundException($"الصلاحية رقم {permissionId} غير موجودة");
                names.Add(permission.Name);
            }

            var me = await _currentUserService.GetUserAsync();
            if (OrganizationRole.IsSystemAdmin(me))
                return;

            var added = names.Where(n => !alreadyInRole.Contains(n)).ToList();
            if (added.Any(AppPermissions.IsBranchManagement))
                throw new UnauthorizedAccessException("لا يمكنك منح صلاحية إدارة الفروع");

            PermissionGrantRules.EnsureWithin(await _permissions.GetAsync(me.Id), added, PermissionGrantRules.GrantMessage);
        }

        private async Task<RoleResponseDto> BuildResponse(Role role)
        {
            var response = _mapper.Map<RoleResponseDto>(role);
            var rolePermissions = await _rolePermissionService.GetByRoleAsync(role.Id);
            response.Permissions = _mapper.Map<List<PermissionResponseDto>>(
                rolePermissions.Select(rp => rp.Permission));
            return response;
        }
    }
}

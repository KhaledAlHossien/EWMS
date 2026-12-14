using Application.Common;
using Application.DTOs.Response.Identity;
using Application.Interfaces.Identity;
using AutoMapper;
using Domain.Entities.Identity;
using MediatR;

namespace Application.Features.Roles.Commands.Update
{
    public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, RoleResponseDto>
    {
        private readonly IRoleService _roleService;
        private readonly IPermissionService _permissionService;
        private readonly IRolePermissionService _rolePermissionService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IUserPermissionService _permissions;
        private readonly IMapper _mapper;

        public UpdateRoleCommandHandler(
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

        public async Task<RoleResponseDto> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
        {
            var role = await _roleService.GetByIdAsync(request.Id)
                ?? throw new KeyNotFoundException("الدور غير موجود");

            var isSuperAdmin = OrganizationRole.IsSystemAdmin(await _currentUserService.GetUserAsync());
            if (!isSuperAdmin && role.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("لا يمكن تعديل دور SuperAdmin إلا من SuperAdmin");

            if (!isSuperAdmin && request.RoleDto.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("فقط SuperAdmin يمكنه إنشاء أو تعديل دور SuperAdmin");

            // مدير النظام يُعرَّف باسم دوره: إعادة تسميته تُفقد صاحبه كل شيء
            if (role.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)
                != request.RoleDto.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("لا يمكن إعادة تسمية دور SuperAdmin ولا تسمية دور آخر به");

            if (await _roleService.ExistsAsync(request.RoleDto.Name, request.Id))
                throw new InvalidOperationException("يوجد دور آخر بنفس الاسم");

            // الصلاحيات الموجودة في الدور قبل التعديل تبقى ولو لم يملكها المعدِّل؛ المضافة وحدها تُفحص
            var current = (await _rolePermissionService.GetByRoleAsync(role.Id)).Select(rp => rp.Permission.Name).ToHashSet();
            await EnsureCanGrantPermissions(request.RoleDto.PermissionIds, current);

            role.Name = request.RoleDto.Name;
            await _roleService.UpdateAsync(role);

            await _rolePermissionService.RemoveByRoleAsync(role.Id);
            var rolePermissions = request.RoleDto.PermissionIds.Distinct().Select(permissionId => new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permissionId
            });
            await _rolePermissionService.AddRangeAsync(rolePermissions);

            var response = _mapper.Map<RoleResponseDto>(role);
            response.Permissions = _mapper.Map<List<PermissionResponseDto>>(
                (await _rolePermissionService.GetByRoleAsync(role.Id)).Select(rp => rp.Permission));
            return response;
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
    }
}

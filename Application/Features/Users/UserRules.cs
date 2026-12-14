using Application.Common;
using Application.Interfaces.Identity;
using Application.Interfaces.Organization;
using Domain.Entities.Identity;

namespace Application.Features.Users
{
    internal static class UserRules
    {
        /// <summary>
        /// مكان الموظف يُحدَّد في نموذج الموظف نفسه، والدور قالب صلاحيات فقط (قرار المستخدم 2026-10-03).
        /// كل الحقول اختيارية (فرع فقط، أو فرع + قسم، أو فرع + قسم + مكتب) ولا تعتمد على الدور،
        /// والأعلى يُشتق من الأدق: المكتب يحدد قسمه، والقسم يحدد فرعه، ويُرفض أي تعارض.
        /// مدير النظام (SuperAdmin) لا يتبع لأي وحدة.
        /// </summary>
        public static async Task<(int? BranchId, int? DepartmentId, int? OfficeId)> EnsureUserReferencesAsync(
            IBranchService branchService,
            IDepartmentService departmentService,
            IOfficeService officeService,
            IRoleService roleService,
            int? branchId,
            int? departmentId,
            int? officeId,
            int roleId)
        {
            var role = await roleService.GetByIdAsync(roleId)
                ?? throw new KeyNotFoundException("الدور غير موجود");

            if (role.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                return (null, null, null);

            int? office = officeId is > 0 ? officeId : null;
            int? department = departmentId is > 0 ? departmentId : null;
            int? branch = branchId is > 0 ? branchId : null;

            if (office != null)
            {
                var o = await officeService.GetByIdAsync(office.Value)
                    ?? throw new KeyNotFoundException("المكتب غير موجود");
                if (department != null && department != o.DepartmentId)
                    throw new InvalidOperationException("المكتب لا يتبع القسم المحدد");
                department = o.DepartmentId;
            }

            if (department != null)
            {
                var d = await departmentService.GetByIdAsync(department.Value)
                    ?? throw new KeyNotFoundException("القسم غير موجود");
                if (branch != null && branch != d.BranchId)
                    throw new InvalidOperationException("القسم لا يتبع الفرع المحدد");
                branch = d.BranchId;
            }
            else if (branch != null && !await branchService.ExistsAsync(branch.Value))
            {
                throw new KeyNotFoundException("الفرع غير موجود");
            }

            return (branch, department, office);
        }

        /// <summary>
        /// من ليس مدير النظام: لا يمنح دور SuperAdmin ولا دوراً فيه إدارة الفروع، ولا يدير مستخدماً خارج فرعه،
        /// وإن تغيّر الدور (currentRoleId = الدور الحالي، null عند الإنشاء) فلا يُسند دوراً فيه صلاحية لا يملكها هو (PT-01).
        /// </summary>
        public static async Task EnsureCanManageUserAsync(
            ICurrentUserService currentUserService,
            IUserPermissionService permissions,
            IRoleService roleService,
            IRolePermissionService rolePermissionService,
            int? branchId,
            int roleId,
            int? currentRoleId)
        {
            var me = await currentUserService.GetUserAsync();
            if (OrganizationRole.IsSystemAdmin(me))
                return;

            var role = await roleService.GetByIdAsync(roleId)
                ?? throw new KeyNotFoundException("الدور غير موجود");

            if (role.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("لا يمكنك منح دور SuperAdmin");

            var rolePermissions = await rolePermissionService.GetByRoleAsync(roleId);
            if (rolePermissions.Any(rp => AppPermissions.IsBranchManagement(rp.Permission.Name)))
                throw new UnauthorizedAccessException("لا يمكنك منح صلاحية إدارة الفروع");

            if (!OrganizationRole.InBranch(me, branchId))
                throw new UnauthorizedAccessException("لا يمكنك إدارة مستخدم خارج فرعك");

            if (currentRoleId != roleId)
                PermissionGrantRules.EnsureWithin(await permissions.GetAsync(me.Id),
                    rolePermissions.Select(rp => rp.Permission.Name), PermissionGrantRules.AssignMessage);
        }

        /// <summary>
        /// تعيين كلمة مرور لمستخدم = القدرة على الدخول بحسابه: من ليس مدير النظام لا يعيّنها لمستخدم
        /// يملك دوره صلاحية لا يملكها هو (PT-01). صلاحيات الهدف من دوره مباشرة، لا من IUserPermissionService
        /// التي تعيد قائمة فارغة للحساب المعطَّل (وإلا عُيِّنت كلمة مرور حساب معطَّل أوسع ثم فُعِّل في الطلب نفسه).
        /// </summary>
        public static async Task EnsureCanSetPasswordAsync(
            ICurrentUserService currentUserService,
            IUserPermissionService permissions,
            IRolePermissionService rolePermissionService,
            User user)
        {
            var me = await currentUserService.GetUserAsync();
            if (OrganizationRole.IsSystemAdmin(me) || me.Id == user.Id)
                return;

            PermissionGrantRules.EnsureWithin(await permissions.GetAsync(me.Id),
                (await rolePermissionService.GetByRoleAsync(user.RoleId)).Select(rp => rp.Permission.Name),
                PermissionGrantRules.PasswordMessage);
        }

        /// <summary>الرقم الذاتي: بلا فراغات وبحروف كبيرة (m201160 = M201160)، والفارغ = null</summary>
        public static string? NormalizePersonalIdNumber(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

        public static async Task EnsureCanChangeExistingUserAsync(ICurrentUserService currentUserService, User user)
        {
            var me = await currentUserService.GetUserAsync();
            if (OrganizationRole.IsSystemAdmin(me))
                return;

            if (!OrganizationRole.InBranch(me, user.BranchId))
                throw new UnauthorizedAccessException("لا يمكنك إدارة مستخدم خارج فرعك");

            if (user.Role?.Name.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) == true)
                throw new UnauthorizedAccessException("لا يمكن تعديل مستخدم SuperAdmin إلا من SuperAdmin");
        }
    }
}

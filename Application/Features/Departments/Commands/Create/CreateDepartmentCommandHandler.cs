using Application.Common;
using Application.DTOs.Response.Organization;
using Application.Interfaces.Identity;
using Application.Interfaces.Organization;
using AutoMapper;
using Domain.Entities.Organization;
using MediatR;

namespace Application.Features.Departments.Commands.Create
{
    public class CreateDepartmentCommandHandler
        : IRequestHandler<CreateDepartmentCommand, DepartmentResponseDto>
    {
        private readonly IDepartmentService _departmentService;
        private readonly IBranchService _branchService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IMapper _mapper;

        public CreateDepartmentCommandHandler(
            IDepartmentService departmentService,
            IBranchService branchService,
            ICurrentUserService currentUserService,
            IMapper mapper)
        {
            _departmentService = departmentService;
            _branchService = branchService;
            _currentUserService = currentUserService;
            _mapper = mapper;
        }

        public async Task<DepartmentResponseDto> Handle(
    CreateDepartmentCommand request,
    CancellationToken cancellationToken)
        {
            // 1. التحقق من وجود الفرع
            if (!await _branchService.ExistsAsync(request.DepartmentDto.BranchId))
                throw new KeyNotFoundException("الفرع المحدد غير موجود");

            var me = await _currentUserService.GetUserAsync();
            if (!OrganizationRole.IsSystemAdmin(me) && !OrganizationRole.InBranch(me, request.DepartmentDto.BranchId))
                throw new UnauthorizedAccessException("لا يمكنك إضافة قسم خارج فرعك");

            // 2. التحقق من عدم تكرار الاسم
            if (await _departmentService.ExistsByNameAsync(request.DepartmentDto.Name))
                throw new InvalidOperationException("يوجد قسم بنفس الاسم مسبقاً");

            // 3. التحويل إلى Entity
            var department = _mapper.Map<Department>(request.DepartmentDto);

            // 4. الحفظ
            var created = await _departmentService.AddAsync(department);

            // 5. ✅ إعادة الجلب مع Include(Branch)
            var withBranch = await _departmentService.GetByIdAsync(created.Id)
                ?? created;

            // 6. إعادة الرد
            return _mapper.Map<DepartmentResponseDto>(withBranch);
        }
    }
}

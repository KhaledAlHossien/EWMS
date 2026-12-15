using Application.Common;
using Application.DTOs.Response.Organization;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Domain.Enums.Organization;
using Application.Interfaces.Organization;
using AutoMapper;
using MediatR;

namespace Application.Features.Departments.Commands.Update
{
    public class UpdateDepartmentCommandHandler
        : IRequestHandler<UpdateDepartmentCommand, DepartmentResponseDto>
    {
        private readonly IDepartmentService _departmentService;
        private readonly IBranchService _branchService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IMapper _mapper;
        private readonly IStudyReferenceService _studyReferences;

        public UpdateDepartmentCommandHandler(
            IDepartmentService departmentService,
            IBranchService branchService,
            ICurrentUserService currentUserService,
            IMapper mapper,
            IStudyReferenceService studyReferences)
        {
            _studyReferences = studyReferences;
            _departmentService = departmentService;
            _branchService = branchService;
            _currentUserService = currentUserService;
            _mapper = mapper;
        }

        public async Task<DepartmentResponseDto> Handle(
            UpdateDepartmentCommand request,
            CancellationToken cancellationToken)
        {
            // 1. جلب القسم
            var department = await _departmentService.GetByIdAsync(request.Id)
                ?? throw new KeyNotFoundException("القسم غير موجود");

            // 2. التحقق من الفرع
            if (!await _branchService.ExistsAsync(request.DepartmentDto.BranchId))
                throw new KeyNotFoundException("الفرع المحدد غير موجود");

            var me = await _currentUserService.GetUserAsync();
            if (!OrganizationRole.IsSystemAdmin(me)
                && (!OrganizationRole.InBranch(me, department.BranchId)
                    || !OrganizationRole.InBranch(me, request.DepartmentDto.BranchId)))
                throw new UnauthorizedAccessException("لا يمكنك تعديل قسم خارج فرعك");

            // 3. التحقق من عدم تكرار الاسم (مع استثناء القسم الحالي)
            if (await _departmentService.ExistsByNameAsync(request.DepartmentDto.Name, request.Id))
                throw new InvalidOperationException("يوجد قسم آخر بنفس الاسم");

            // 3.1 قسم التنسيق والارتباط لا يُغيَّر نوعه وهو يتابع دراسات فروع جغرافية جارية (تُدار مراحلها ومهامها منه)
            if (department.Kind == DepartmentKind.CentralGeographic && request.DepartmentDto.Kind != DepartmentKind.CentralGeographic
                && await _studyReferences.FollowsLiveRegionalStudyAsync(department.Id))
                throw new InvalidOperationException(DepartmentKinds.CoordinationInUse);

            // 4. تحديث الحقول
            _mapper.Map(request.DepartmentDto, department);

            // 5. الحفظ
            await _departmentService.UpdateAsync(department);

            // 6. إعادة الرد
            return _mapper.Map<DepartmentResponseDto>(department);
        }
    }
}

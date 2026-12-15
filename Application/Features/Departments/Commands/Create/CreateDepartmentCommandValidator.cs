using Application.Common;
using FluentValidation;

namespace Application.Features.Departments.Commands.Create
{
    public class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
    {
        public CreateDepartmentCommandValidator()
        {
            RuleFor(x => x.DepartmentDto.Name)
                .NotEmpty().WithMessage("اسم القسم مطلوب")
                .MaximumLength(100).WithMessage("اسم القسم لا يتجاوز 100 حرف");

            RuleFor(x => x.DepartmentDto.Description)
                .MaximumLength(500).WithMessage("الوصف لا يتجاوز 500 حرف");

            RuleFor(x => x.DepartmentDto.BranchId)
                .GreaterThan(0).WithMessage("يجب اختيار فرع");

            RuleFor(x => x.DepartmentDto.Kind)
                .Must(DepartmentKinds.IsValid).WithMessage(DepartmentKinds.InvalidKind);
        }
    }
}

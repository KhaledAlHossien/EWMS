using FluentValidation;

namespace Application.Features.EngineeringSupervision.Complaints.Commands.Update
{
    public class UpdateSupervisionComplaintCommandValidator : AbstractValidator<UpdateSupervisionComplaintCommand>
    {
        public UpdateSupervisionComplaintCommandValidator() => RuleFor(x => x.Dto).SetValidator(new SupervisionComplaintFormValidator());
    }
}

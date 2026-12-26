using Application.Interfaces.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Delete
{
    public class DeleteStudySubBeneficiaryCommandHandler : IRequestHandler<DeleteStudySubBeneficiaryCommand, Unit>
    {
        private readonly IStudyLookupService _service;

        public DeleteStudySubBeneficiaryCommandHandler(IStudyLookupService service)
        {
            _service = service;
        }

        public async Task<Unit> Handle(DeleteStudySubBeneficiaryCommand request, CancellationToken ct)
        {
            var entity = await _service.GetSubBeneficiaryAsync(request.Id) ?? throw new KeyNotFoundException("الجهة الفرعية غير موجودة");
            if ((await _service.SubBeneficiariesInUseAsync([entity.Id])).Count > 0)
                throw new InvalidOperationException("لا تُحذف جهة فرعية مختارة في طلبات دراسة أو مشاريع إشراف — عطّلها بدلاً من ذلك");
            await _service.RemoveAsync(entity);
            return Unit.Value;
        }
    }
}

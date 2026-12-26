using Application.Interfaces.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.Lookups.Catalogs.Commands.Delete
{
    public class DeleteStudyLookupCommandHandler : IRequestHandler<DeleteStudyLookupCommand, Unit>
    {
        private readonly IStudyLookupService _service;

        public DeleteStudyLookupCommandHandler(IStudyLookupService service)
        {
            _service = service;
        }

        public async Task<Unit> Handle(DeleteStudyLookupCommand request, CancellationToken ct)
        {
            if (request.Kind == StudyLookupKind.Beneficiary)
            {
                var entity = await _service.GetBeneficiaryAsync(request.Id) ?? throw new KeyNotFoundException("الجهة المستفيدة غير موجودة");
                if (await _service.BeneficiaryInUseAsync(entity.Id))
                    throw new InvalidOperationException("لا تُحذف جهة مستفيدة مستخدمة في طلبات دراسة أو مشاريع إشراف — عطّلها بدلاً من ذلك");
                if (await _service.BeneficiaryHasSubsAsync(entity.Id))
                    throw new InvalidOperationException("لا تُحذف جهة مستفيدة لها جهات فرعية — احذف جهاتها الفرعية أولاً أو عطّلها");
                await _service.RemoveAsync(entity);
                return Unit.Value;
            }
            if (request.Kind == StudyLookupKind.AttachmentType)
            {
                var entity = await _service.GetAttachmentTypeAsync(request.Id) ?? throw new KeyNotFoundException("نوع المرفق غير موجود");
                if (await _service.AttachmentTypeInUseAsync(entity.Id))
                    throw new InvalidOperationException("لا يُحذف نوع مرفق مستخدم — عطّله بدلاً من ذلك");
                await _service.RemoveAsync(entity);
            }
            else
            {
                var entity = await _service.GetDisciplineAsync(request.Id) ?? throw new KeyNotFoundException("الاختصاص غير موجود");
                if (await _service.DisciplineInUseAsync(entity.Id))
                    throw new InvalidOperationException("لا يُحذف اختصاص مستخدم في ردود أو أوامر بدء — عطّله بدلاً من ذلك");
                await _service.RemoveAsync(entity);
            }
            return Unit.Value;
        }
    }
}

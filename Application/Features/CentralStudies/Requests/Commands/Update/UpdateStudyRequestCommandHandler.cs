using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Commands.Update
{
    public class UpdateStudyRequestCommandHandler : IRequestHandler<UpdateStudyRequestCommand, StudyRequestDto>
    {
        private readonly IStudyRequestService _service;
        private readonly StudyKit _kit;
        private readonly StudyRequestSupport _support;

        public UpdateStudyRequestCommandHandler(IStudyRequestService service, StudyKit kit, StudyRequestSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyRequestDto> Handle(UpdateStudyRequestCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            StudyRules.EnsureEditable(entity.Status);
            // طلب برقم رسمي لا يصير شفهياً (2026-12-20)؛ مسودة شفهية موجودة تبقى كما هي إلى أن يُسجَّل رقمها
            if (request.Dto.IsVerbal && !entity.IsVerbal) throw new InvalidOperationException(StudyRequestSupport.VerbalClosed);
            await _support.EnsureSiteAsync(request.Dto.SiteId);
            if (!request.Dto.IsVerbal && await _service.NumberExistsAsync(request.Dto.RequestNumber.Trim(), entity.Id))
                throw new InvalidOperationException(string.Format(StudyRequestSupport.DuplicateNumber, request.Dto.RequestNumber.Trim()));

            var beneficiary = await _support.BeneficiaryAsync(request.Dto.MainBeneficiaryId, entity);
            var sub = await _support.SubBeneficiaryAsync(request.Dto.SubBeneficiaryId, request.Dto.MainBeneficiaryId!.Value,
                request.Dto.SubBeneficiary, entity);
            // فرع الدراسة يتغير في المسودة (لا مستند بعدها بعد)، ومعه فرع الطلب في النظام
            var studyBranch = await _support.StudyBranchAsync(request.Dto.StudyBranchId, viewer, entity);
            _kit.Mapper.Map(request.Dto, entity);
            entity.StudyBranchId = studyBranch.Id;
            entity.StudyBranch = studyBranch;
            entity.BranchId = studyBranch.BranchId;
            entity.MainBeneficiary = beneficiary.Name;
            entity.EntityCode = beneficiary.Code;
            (entity.SubBeneficiaryId, entity.SubBeneficiary) = sub;
            StudyRequestSupport.Normalize(entity);
            entity.Status = StudyDocumentStatus.Draft;
            entity.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(entity, request.Dto.RowVersion);
            await _kit.LogAsync(entity.Id, StudyEntityType.Request, entity.Id, StudyLogAction.Edited,
                $"عدّل الطلب {entity.RequestNumber}");
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}

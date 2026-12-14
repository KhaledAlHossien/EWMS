using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.Requests.Commands.Create
{
    public class CreateStudyRequestCommandHandler : IRequestHandler<CreateStudyRequestCommand, StudyRequestDto>
    {
        private readonly IStudyRequestService _service;
        private readonly StudyKit _kit;
        private readonly StudyRequestSupport _support;

        public CreateStudyRequestCommandHandler(IStudyRequestService service, StudyKit kit, StudyRequestSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyRequestDto> Handle(CreateStudyRequestCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            // فرع الدراسة المختار (المركزية أو فرع جغرافي) يحدد المسار، وفرعه في النظام هو فرع الطلب (حدّ الصلاحيات)
            var studyBranch = await _support.StudyBranchAsync(request.Dto.StudyBranchId, viewer);
            await _support.EnsureSiteAsync(request.Dto.SiteId);

            var entity = _kit.Mapper.Map<StudyRequest>(request.Dto);
            var beneficiary = await _support.BeneficiaryAsync(request.Dto.MainBeneficiaryId);
            entity.MainBeneficiary = beneficiary.Name;
            entity.EntityCode = beneficiary.Code;
            (entity.SubBeneficiaryId, entity.SubBeneficiary) = await _support.SubBeneficiaryAsync(
                request.Dto.SubBeneficiaryId, request.Dto.MainBeneficiaryId!.Value, request.Dto.SubBeneficiary);
            StudyRequestSupport.Normalize(entity);
            if (!entity.IsVerbal && await _service.NumberExistsAsync(entity.RequestNumber))
                throw new InvalidOperationException(string.Format(StudyRequestSupport.DuplicateNumber, entity.RequestNumber));
            entity.StudyBranchId = studyBranch.Id;
            entity.BranchId = studyBranch.BranchId;
            entity.CreatedByUserId = viewer.Id;
            entity.Status = StudyDocumentStatus.Draft;
            entity.CreatedAt = DateTime.Now;

            await _service.AddAsync(entity);
            await _kit.LogAsync(entity.Id, StudyEntityType.Request, entity.Id, StudyLogAction.Created,
                entity.IsVerbal ? "سجّل طلب تجهيز دراسة شفهياً (بانتظار رقمه الرسمي)" : $"سجّل طلب تجهيز الدراسة {entity.RequestNumber}",
                $"{entity.MainBeneficiary} — فرع الدراسة: {studyBranch.Name}");
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}

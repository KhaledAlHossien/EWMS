using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using MediatR;

namespace Application.Features.CentralStudies.StartOrders.Commands.Submit
{
    public class SubmitStudyStartOrderCommandHandler : IRequestHandler<SubmitStudyStartOrderCommand, StudyStartOrderDto>
    {
        private readonly IStudyStartOrderService _service;
        private readonly StudyKit _kit;
        private readonly StudyStartOrderSupport _support;

        public SubmitStudyStartOrderCommandHandler(IStudyStartOrderService service, StudyKit kit, StudyStartOrderSupport support)
        {
            _service = service;
            _kit = kit;
            _support = support;
        }

        public async Task<StudyStartOrderDto> Handle(SubmitStudyStartOrderCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id, viewer);
            StudyRules.EnsureEditable(entity.Status);
            StudyRules.EnsureRegionalFollower(viewer, entity.Response.Assignment);
            await _kit.EnsureCanIssueCentralDocumentAsync(viewer, entity.Response.Assignment.Request, StudyRules.CentralStartOrderNotCoordination);
            // الكوادر إلزامية في أمر بدء المركزية فقط (اختصاص واحد على الأقل بعدد > 0)، واختيارية في الفرع الجغرافي
            if (entity.ProjectName == null)
                throw new InvalidOperationException("اكتب اسم المشروع قبل الإرسال — يُنشأ المشروع به تلقائياً عند اعتماد الأمر");
            if (!entity.Staff.Any(s => s.StaffCount > 0) && !StudyRules.IsRegional(entity.Response.Assignment.Request))
                throw new InvalidOperationException("حدد عدد الكوادر الهندسية لاختصاص واحد على الأقل قبل الإرسال");

            entity.Status = StudyDocumentStatus.PendingApproval;
            entity.UpdatedAt = DateTime.Now;
            await _kit.ResetApprovalsAsync(StudyEntityType.StartOrder, entity.Id);
            await _service.UpdateAsync(entity);

            await _kit.LogAsync(entity.Response.Assignment.RequestId, StudyEntityType.StartOrder, entity.Id, StudyLogAction.Submitted,
                $"أرسل أمر البدء {entity.OrderNumber} للاعتماد");
            await _kit.NotifyNextSignersAsync(ApprovalOwner.Of(entity));
            return await _support.DetailAsync(entity.Id, viewer);
        }
    }
}

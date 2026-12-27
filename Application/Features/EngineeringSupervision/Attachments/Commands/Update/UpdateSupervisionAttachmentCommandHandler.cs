using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Update
{
    /// <summary>نوع المرفق وشرحه والملاحظة التي يوثّقها؛ الملف نفسه لا يُستبدل (يُحذف ويُرفع غيره)</summary>
    public class UpdateSupervisionAttachmentCommandHandler : IRequestHandler<UpdateSupervisionAttachmentCommand, SupervisionAttachmentDto>
    {
        private readonly ISupervisionAttachmentService _service;
        private readonly SupervisionAttachmentSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionAttachmentCommandHandler(ISupervisionAttachmentService service, SupervisionAttachmentSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionAttachmentDto> Handle(UpdateSupervisionAttachmentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var attachment = await _support.LoadAsync(request.Id);
            var owner = await _support.OwnerAsync(attachment, viewer);
            SupervisionAttachmentSupport.EnsureCanWrite(owner);

            var (kind, caption) = ((SupervisionAttachmentKind)request.Dto.Kind, SupervisionRules.Clean(request.Dto.Caption));
            if (kind != attachment.Kind) await _support.EnsureKeepsScanAsync(owner, attachment);
            var before = (await _service.GetDtoAsync(attachment.Id))!;
            attachment.FindingId = await _support.FindingAsync(request.Dto.FindingId, owner);
            attachment.Kind = kind;
            attachment.Caption = caption;
            await _service.UpdateAsync(attachment);

            var after = await _support.DtoAsync(attachment.Id, owner);
            var changes = new SupervisionChanges()
                .Add("النوع", before.KindName, after.KindName)
                .Add("الشرح", before.Caption, after.Caption)
                .Add("الملاحظة", before.FindingRefNumber, after.FindingRefNumber);
            if (changes.Any)
                await _support.LogAsync(owner, attachment.Id, SupervisionLogAction.Edited, $"عدّل بيانات المرفق «{attachment.FileName}» في {owner.Label}", viewer, changes.Text);
            return after;
        }
    }
}

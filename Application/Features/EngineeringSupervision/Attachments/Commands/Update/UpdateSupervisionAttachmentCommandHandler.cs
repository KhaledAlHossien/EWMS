using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Update
{
    /// <summary>نوع المرفق وشرحه؛ الملف نفسه لا يُستبدل (يُحذف ويُرفع غيره)</summary>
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
            SupervisionAttachmentSupport.EnsureCanWrite(owner, viewer);

            var (kind, caption) = ((SupervisionAttachmentKind)request.Dto.Kind, SupervisionRules.Clean(request.Dto.Caption));
            var changes = new SupervisionChanges()
                .Add("النوع", SupervisionRules.Name(attachment.Kind), SupervisionRules.Name(kind))
                .Add("الشرح", attachment.Caption, caption);
            if (changes.Any)
            {
                attachment.Kind = kind;
                attachment.Caption = caption;
                await _service.UpdateAsync(attachment);
                await _support.LogAsync(owner, attachment.Id, SupervisionLogAction.Edited, $"عدّل بيانات المرفق «{attachment.FileName}» في {owner.Label}", viewer, changes.Text);
            }
            var dto = (await _service.GetDtoAsync(attachment.Id))!;
            dto.CanEdit = dto.CanDelete = true;
            return dto;
        }
    }
}

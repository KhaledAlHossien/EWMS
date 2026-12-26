using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.MapLayers;
using Application.Interfaces.Common;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Attachments.Commands.Upload
{
    /// <summary>ملف واحد تدفقاً إلى مجلد المرفقات كمرفقات الدراسات: كل الفحوص قبل استقبال أي بايت، ونوعه من محتواه</summary>
    public class UploadSupervisionAttachmentCommandHandler : IRequestHandler<UploadSupervisionAttachmentCommand, SupervisionAttachmentDto>
    {
        private readonly ISupervisionAttachmentService _service;
        private readonly IFileStore _files;
        private readonly SupervisionAttachmentSupport _support;
        private readonly SupervisionKit _kit;

        public UploadSupervisionAttachmentCommandHandler(ISupervisionAttachmentService service, IFileStore files, SupervisionAttachmentSupport support, SupervisionKit kit)
        {
            _service = service;
            _files = files;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionAttachmentDto> Handle(UploadSupervisionAttachmentCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var owner = await _support.OwnerAsync((SupervisionEntityType)request.OwnerType, request.OwnerId, viewer);
            SupervisionAttachmentSupport.EnsureCanWrite(owner, viewer);
            if (await _service.CountForOwnerAsync(owner.Type, owner.Id) >= SupervisionAttachmentRules.MaxFilesPerOwner)
                throw new InvalidOperationException($"المرفقات {SupervisionAttachmentRules.MaxFilesPerOwner} ملف على الأكثر لكل سجل");

            string? originalName = null;
            await using var staged = await _files.StageAsync(FileAreas.Supervision, owner.Folder,
                async (destination, token) => originalName = await request.Upload.CopyFileToAsync(destination, token), ct);
            if (originalName == null || staged.Size == 0) throw new InvalidOperationException("اختر ملفاً غير فارغ");

            var name = MapFileRules.SafeFileName(originalName);
            MapFileRules.Detected? detected;
            await using (var content = staged.OpenRead()) detected = MapFileRules.Detect(content, name);
            if (detected == null || !detected.Kinds.Any(k => SupervisionAttachmentRules.AllowedKinds.Contains(k)))
                throw new InvalidOperationException(SupervisionAttachmentRules.Unsupported(name));

            // الملف أولاً ثم السجل: إن فشل حفظ السجل يُحذف الملف فوراً
            await staged.CommitAsync();
            var attachment = new SupervisionAttachment
            {
                ProjectId = owner.Type == SupervisionEntityType.Project ? owner.Id : null,
                ContractId = owner.Type == SupervisionEntityType.Contract ? owner.Id : null,
                ContractorId = owner.Type == SupervisionEntityType.Contractor ? owner.Id : null,
                GuaranteeId = owner.Type == SupervisionEntityType.Guarantee ? owner.Id : null,
                Kind = (SupervisionAttachmentKind)request.Kind,
                Caption = SupervisionRules.Clean(request.Caption),
                FileName = name,
                ContentType = detected.ContentType,
                Size = staged.Size,
                StorageKey = staged.Key,
                UploadedByUserId = viewer.Id,
                UploadedAt = DateTime.Now
            };
            try
            {
                await _service.AddAsync(attachment);
            }
            catch
            {
                await staged.RevertAsync();
                throw;
            }
            await _support.LogAsync(owner, attachment.Id, SupervisionLogAction.Created, $"أرفق «{name}» ب{owner.Label}", viewer,
                $"النوع: {SupervisionRules.Name(attachment.Kind)}{(attachment.Caption is string caption ? $"\nالشرح: {caption}" : string.Empty)}");

            var dto = (await _service.GetDtoAsync(attachment.Id))!;
            dto.CanEdit = dto.CanDelete = true;
            return dto;
        }
    }
}

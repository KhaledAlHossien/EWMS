using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Warnings
{
    /// <summary>ما تتشاركه عمليات إنذارات المقاولين: تطبيق النموذج، والـ DTO بتنبيهاته</summary>
    public class SupervisionWarningSupport
    {
        private readonly ISupervisionWarningService _service;
        private readonly SupervisionDocumentSupport _documents;

        public SupervisionWarningSupport(ISupervisionWarningService service, SupervisionDocumentSupport documents)
        {
            _service = service;
            _documents = documents;
        }

        public static void Apply(SupervisionWarningFormDto dto, SupervisionDocument document)
        {
            SupervisionDocumentSupport.ApplyHeader(document, dto);
            var warning = document.Warning!;
            warning.Reason = (SupervisionWarningReason)dto.Reason;
            warning.RequiredAction = dto.RequiredAction.Trim();
            if (warning.Deadline != dto.Deadline.Date) warning.DeadlineNotifiedAt = null;
            warning.Deadline = dto.Deadline.Date;
        }

        private static SupervisionWarningDto Complete(SupervisionWarningDto dto)
        {
            dto.ReasonName = SupervisionRules.Name((SupervisionWarningReason)dto.Reason);
            if (dto.Document.Status == (int)SupervisionDocumentStatus.Archived) dto.DaysLeft = (dto.Deadline.Date - DateTime.Today).Days;
            return dto;
        }

        public async Task<List<SupervisionWarningDto>> ListAsync(IReadOnlyList<SupervisionDocumentDto> headers, Viewer viewer)
        {
            var items = SupervisionDocumentSupport.Join(headers, await _service.GetDtosAsync(headers.Select(h => h.Id).ToList()), viewer);
            items.ForEach(i => Complete(i));
            return items;
        }

        public async Task<SupervisionWarningDto> DetailAsync(SupervisionDocument document, Viewer viewer)
        {
            var header = await _documents.HeaderAsync(document.Id, viewer);
            var dto = (await _service.GetDtosAsync([document.Id])).GetValueOrDefault(document.Id)
                ?? throw SupervisionDocumentSupport.NotFound(SupervisionDocumentKind.ContractorWarning);
            dto.Document = header;
            Complete(dto);
            var others = (await _service.GetForContractAsync(document.ContractId!.Value)).Where(w => w.DocumentId != document.Id && w.Reason == (SupervisionWarningReason)dto.Reason).ToList();
            if (document.Status != SupervisionDocumentStatus.Archived)
            {
                if (others.FirstOrDefault(w => w.Status == SupervisionDocumentStatus.Archived && w.Deadline.Date >= DateTime.Today) is { } current)
                    header.Warnings.Add($"للعقد إنذار بالمخالفة نفسها لم تنتهِ مهلته: {current.Number} (حتى {current.Deadline:yyyy/MM/dd})");
            }
            else if (dto.DaysLeft < 0)
            {
                header.Warnings.Add($"انتهت مهلة الإنذار في {dto.Deadline:yyyy/MM/dd} — إن لم يستجب المقاول يُنظر في إنذار ثانٍ أو في فسخ العقد");
            }
            return dto;
        }
    }
}

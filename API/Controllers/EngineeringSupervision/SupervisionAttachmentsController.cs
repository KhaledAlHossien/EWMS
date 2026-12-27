using API.Uploads;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Attachments.Commands.Delete;
using Application.Features.EngineeringSupervision.Attachments.Commands.Update;
using Application.Features.EngineeringSupervision.Attachments.Commands.Upload;
using Application.Features.EngineeringSupervision.Attachments.Queries.GetByOwner;
using Application.Features.EngineeringSupervision.Attachments.Queries.GetFile;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — المرفقات. ownerType: 1 مشروع، 2 عقد، 3 مقاول، 4 كفالة، 9 وثيقة (بكل أنواعها ومنها الزيارة). العرض بصلاحية عرض
    /// المالك، والرفع والتعديل والحذف بصلاحية تعديله ما دام المشروع مفتوحاً. ملف واحد لكل طلب، بلا سقف للحجم، و100 ملف لكل سجل.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionAttachments")]
    [Authorize]
    public class SupervisionAttachmentsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionAttachmentsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("ByOwner")]
        [Authorize(Policy = "AnySupervisionView")]
        public async Task<ActionResult<List<SupervisionAttachmentDto>>> ByOwner([FromQuery] int ownerType, [FromQuery] int ownerId)
            => Ok(await _mediator.Send(new GetSupervisionAttachmentsQuery(ownerType, ownerId)));

        /// <summary>
        /// جسم multipart/form-data فيه حقل ملف واحد (file)، والبيانات في عنوان الطلب كي تُفحص الصلاحية قبل استقبال الملف.
        /// kind: 1 صورة الوثيقة الموقّعة، 2 صورة ميدانية، 3 كتاب، 4 ملف آخر. findingId لصورة زيارة توثّق ملاحظة.
        /// </summary>
        [HttpPost("Upload")]
        [Authorize(Policy = "AnySupervisionAttachmentWrite")]
        [DisableRequestSizeLimit]
        [DisableFormValueModelBinding]
        public async Task<ActionResult<SupervisionAttachmentDto>> Upload([FromQuery] int ownerType, [FromQuery] int ownerId, [FromQuery] int kind,
            [FromQuery] string? caption, [FromQuery] int? findingId, CancellationToken ct)
            => Ok(await _mediator.Send(new UploadSupervisionAttachmentCommand(ownerType, ownerId, kind, caption, new MultipartUploadReader(Request), findingId), ct));

        /// <summary>النوع والشرح والملاحظة المرتبطة</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "AnySupervisionAttachmentWrite")]
        public async Task<ActionResult<SupervisionAttachmentDto>> Update(int id, [FromBody] SupervisionAttachmentFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionAttachmentCommand(id, dto)));

        /// <summary>الصورة وPDF في الصفحة، أو تنزيل مع ?download=true (وما لا يُعاين يُنزَّل دائماً). يدعم الاستئناف (Range)</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionView")]
        public async Task<IActionResult> Get(int id, [FromQuery] bool download = false)
        {
            var file = await _mediator.Send(new GetSupervisionAttachmentFileQuery(id));
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return download || !file.Previewable
                ? File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true)
                : File(file.Content, file.ContentType, enableRangeProcessing: true);
        }

        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "AnySupervisionAttachmentWrite")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionAttachmentCommand(id));
            return Ok(new { message = "حُذف المرفق" });
        }
    }
}

using API.Uploads;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Attachments.Commands.Delete;
using Application.Features.CentralStudies.Attachments.Commands.Upload;
using Application.Features.CentralStudies.Attachments.Queries.GetByOwner;
using Application.Features.CentralStudies.Attachments.Queries.GetFile;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>
    /// مرفقات فرع الدراسات. ownerType: 1 طلب، 2 تكليف، 3 رد، 4 أمر بدء، 5 مشروع، 8 مخطط، 9 نسخة معمارية.
    /// العرض بصلاحية عرض المالك، والرفع والحذف بصلاحية تعديله. ملف واحد لكل طلب رفع، بلا سقف للحجم، و100 ملف للسجل.
    /// المحتوى في مجلد المرفقات على الخادم دائماً (FileStorage:Root)، والرفع والتنزيل تدفقاً.
    /// </summary>
    [ApiController]
    [Route("api/StudyAttachments")]
    [Authorize]
    public class StudyAttachmentsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyAttachmentsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("ByOwner")]
        [Authorize(Policy = "AnyStudyView")]
        public async Task<ActionResult<List<StudyAttachmentDto>>> ByOwner([FromQuery] int ownerType, [FromQuery] int ownerId)
            => Ok(await _mediator.Send(new GetStudyAttachmentsQuery(ownerType, ownerId)));

        /// <summary>
        /// Upload?ownerType=&amp;ownerId=&amp;attachmentTypeId= مع جسم multipart/form-data فيه حقل ملف واحد (file).
        /// المعرّفات في عنوان الطلب كي تُفحص الصلاحية قبل استقبال الملف، والملف يُقرأ تدفقاً بلا سقف للحجم.
        /// </summary>
        [HttpPost("Upload")]
        [Authorize(Policy = "AnyStudyAttachmentWrite")]
        [DisableRequestSizeLimit]
        [DisableFormValueModelBinding]
        public async Task<ActionResult<StudyAttachmentDto>> Upload([FromQuery] int ownerType, [FromQuery] int ownerId,
            [FromQuery] int attachmentTypeId, CancellationToken ct)
            => Ok(await _mediator.Send(new UploadStudyAttachmentCommand(ownerType, ownerId, attachmentTypeId,
                new MultipartUploadReader(Request)), ct));

        /// <summary>عرض الصورة/PDF داخل الصفحة، أو تنزيل الملف مع ?download=true (غير القابل للمعاينة يُنزَّل دائماً)</summary>
        [HttpGet("Get/{id}")]
        [Authorize(Policy = "AnyStudyView")]
        public async Task<IActionResult> Get(int id, [FromQuery] bool download = false)
        {
            var file = await _mediator.Send(new GetStudyAttachmentFileQuery(id));
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            // تدفق من القرص مع دعم Range: تنزيل الملفات الكبيرة يُستأنف إن انقطع
            return download || !file.Previewable
                ? File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true)
                : File(file.Content, file.ContentType, enableRangeProcessing: true);
        }

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "AnyStudyAttachmentWrite")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyAttachmentCommand(id));
            return Ok(new { message = "تم حذف المرفق" });
        }
    }
}

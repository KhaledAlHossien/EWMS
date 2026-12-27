using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents.Commands.Archive;
using Application.Features.EngineeringSupervision.Documents.Commands.Create;
using Application.Features.EngineeringSupervision.Documents.Commands.Delete;
using Application.Features.EngineeringSupervision.Documents.Commands.ReturnToDraft;
using Application.Features.EngineeringSupervision.Documents.Commands.Submit;
using Application.Features.EngineeringSupervision.Documents.Commands.Update;
using Application.Features.EngineeringSupervision.Documents.Queries.GetAll;
using Application.Features.EngineeringSupervision.Documents.Queries.GetById;
using Application.Features.EngineeringSupervision.Documents.Queries.GetPrint;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — الوثائق: ملف المشروع والعقد كاملاً بكل أنواعه، وإدارة الأنواع البسيطة (لجنة التنفيذ، استلام الموقع، أمر المباشرة،
    /// كتاب انتهاء الأعمال، ورق الأرشيف، وقرارا تشكيل لجنتي الاستلام). ولكل الأنواع من هنا: الورقي (isElectronic=false) مسودة ← صورته
    /// الموقّعة ← أرشفة تقفله ويثبت أثره على العقد؛ والإلكتروني مسودة ← إرسال للتوقيع ← تواقيعه بترتيبها ← أرشفة تلقائية بآخرها.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionDocuments")]
    [Authorize]
    public class SupervisionDocumentsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionDocumentsController(IMediator mediator) => _mediator = mediator;

        /// <summary>الأنواع التي يملك المستخدم صلاحية عرضها، الأحدث تاريخاً أولاً. awaitingScan = مسودات بلا صورة موقّعة</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "AnySupervisionDocumentView")]
        public async Task<ActionResult<PagedResultDto<SupervisionDocumentDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionDocumentsQuery(filter)));

        /// <summary>رأس وثيقة من أي نوع بتواقيعها؛ وتفاصيل كل نوع من صفحته</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionDocumentDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionDocumentByIdQuery(id)));

        /// <summary>الجزء المشترك لطباعة أي وثيقة: الترويسة وبيانات المشروع والعقد، وصور التواقيع كما حُفظت وقت القرار</summary>
        [HttpGet("Print/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionDocumentPrintDto>> Print(int id)
            => Ok(await _mediator.Send(new GetSupervisionDocumentPrintQuery(id)));

        /// <summary>الأنواع 1، 2، 3، 8–12، 40، 47</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionDocument")]
        public async Task<ActionResult<SupervisionDocumentDto>> Create([FromBody] SupervisionDocumentFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionDocumentCommand(dto)));

        /// <summary>المسودة أو المرفوضة؛ النوع والمشروع والعقد لا يتغيرون</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionDocument")]
        public async Task<ActionResult<SupervisionDocumentDto>> Update(int id, [FromBody] SupervisionDocumentFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionDocumentCommand(id, dto)));

        /// <summary>مسودة بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionDocument")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionDocumentCommand(id));
            return Ok(new { message = "حُذفت الوثيقة" });
        }

        /// <summary>
        /// وثيقة إلكترونية (isElectronic) مكتملة المحتوى تُرسل إلى موقّعيها وتُقفل حتى يقرروا؛ يطلبها من يعدّل نوعها. وبعد رفض تُرسل
        /// من جديد إلى الجميع
        /// </summary>
        [HttpPut("Submit/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentSubmit")]
        public async Task<ActionResult<SupervisionDocumentDto>> Submit(int id, [FromBody] SupervisionVersionDto dto)
            => Ok(await _mediator.Send(new SubmitSupervisionDocumentCommand(id, dto.RowVersion)));

        /// <summary>
        /// وثيقة ورقية بعد رفع صورتها الموقّعة: تُقفل، وأمر المباشرة يبدأ مدة العقد، وكتاب الانتهاء ينهيها، ومحضر الحصر يدخل في
        /// المنفَّذ. والإلكترونية تُؤرشف وحدها بآخر توقيع، وتُؤرشف من هنا حين تنتظر صورة من وقّع على الورق
        /// </summary>
        [HttpPut("Archive/{id:int}")]
        [Authorize(Policy = "ArchiveSupervisionDocument")]
        public async Task<ActionResult<SupervisionDocumentDto>> Archive(int id, [FromBody] SupervisionVersionDto dto)
            => Ok(await _mediator.Send(new ArchiveSupervisionDocumentCommand(id, dto.RowVersion)));

        /// <summary>
        /// بسبب: وثيقة مؤرشفة تعود مسودة لتصحيحها ويُتراجع عن أثرها، أو وثيقة بانتظار التواقيع تُسحب (وتُمحى تواقيعها)، أو زيارة ملغاة
        /// تعود مخططة
        /// </summary>
        [HttpPut("ReturnToDraft/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentReturn")]
        public async Task<ActionResult<SupervisionDocumentDto>> ReturnToDraft(int id, [FromBody] SupervisionReasonDto dto)
            => Ok(await _mediator.Send(new ReturnSupervisionDocumentCommand(id, dto)));
    }
}

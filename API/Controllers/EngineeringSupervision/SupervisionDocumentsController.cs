using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Documents.Commands.Archive;
using Application.Features.EngineeringSupervision.Documents.Commands.Create;
using Application.Features.EngineeringSupervision.Documents.Commands.Delete;
using Application.Features.EngineeringSupervision.Documents.Commands.ReturnToDraft;
using Application.Features.EngineeringSupervision.Documents.Commands.Update;
using Application.Features.EngineeringSupervision.Documents.Queries.GetAll;
using Application.Features.EngineeringSupervision.Documents.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — الوثائق: ملف المشروع والعقد كاملاً بكل أنواعه، وإدارة الأنواع البسيطة (لجنة التنفيذ، استلام الموقع، أمر المباشرة،
    /// كتاب انتهاء الأعمال، ورق الأرشيف). مسودة ← ترفع صورتها الموقّعة ← أرشفة (تقفلها ويثبت أثرها على العقد)، والأرشفة هنا لكل
    /// الأنواع ومنها الزيارات ومحاضر الحصر وتقارير المواد.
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

        /// <summary>رأس وثيقة من أي نوع؛ وتفاصيل الزيارة والحصر والمواد من صفحاتها</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentView")]
        public async Task<ActionResult<SupervisionDocumentDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionDocumentByIdQuery(id)));

        /// <summary>الأنواع 1، 2، 3، 8–12</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionDocument")]
        public async Task<ActionResult<SupervisionDocumentDto>> Create([FromBody] SupervisionDocumentFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionDocumentCommand(dto)));

        /// <summary>المسودة فقط؛ النوع والمشروع والعقد لا يتغيرون</summary>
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

        /// <summary>أي نوع بعد رفع صورته الموقّعة: يُقفل، وأمر المباشرة يبدأ مدة العقد، وكتاب الانتهاء ينهيها، ومحضر الحصر يدخل في المنفَّذ</summary>
        [HttpPut("Archive/{id:int}")]
        [Authorize(Policy = "ArchiveSupervisionDocument")]
        public async Task<ActionResult<SupervisionDocumentDto>> Archive(int id, [FromBody] SupervisionVersionDto dto)
            => Ok(await _mediator.Send(new ArchiveSupervisionDocumentCommand(id, dto.RowVersion)));

        /// <summary>وثيقة مؤرشفة تعود مسودة لتصحيحها بسبب، ويُتراجع عن أثرها؛ أو زيارة ملغاة تعود مخططة</summary>
        [HttpPut("ReturnToDraft/{id:int}")]
        [Authorize(Policy = "ArchiveSupervisionDocument")]
        public async Task<ActionResult<SupervisionDocumentDto>> ReturnToDraft(int id, [FromBody] SupervisionReasonDto dto)
            => Ok(await _mediator.Send(new ReturnSupervisionDocumentCommand(id, dto)));
    }
}

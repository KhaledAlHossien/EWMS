using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Create;
using Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Delete;
using Application.Features.EngineeringSupervision.Changes.Annexes.Commands.Update;
using Application.Features.EngineeringSupervision.Changes.Annexes.Queries.GetById;
using Application.Features.EngineeringSupervision.Changes.Commands.Create;
using Application.Features.EngineeringSupervision.Changes.Commands.Delete;
using Application.Features.EngineeringSupervision.Changes.Commands.Update;
using Application.Features.EngineeringSupervision.Changes.Queries.GetAll;
using Application.Features.EngineeringSupervision.Changes.Queries.GetById;
using Application.Features.EngineeringSupervision.Changes.Queries.GetFormData;
using Application.Features.EngineeringSupervision.Changes.Queries.Preview;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — أوامر التغيير وملاحق العقود: يوقّعهما قسم العقود ثم رئيس الفرع، ويسري الأمر بآخر توقيع. الإرسال والأرشفة والإعادة
    /// والطباعة في SupervisionDocuments
    /// </summary>
    [ApiController]
    [Route("api/SupervisionContractChanges")]
    [Authorize]
    public class SupervisionContractChangesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionContractChangesController(IMediator mediator) => _mediator = mediator;

        /// <summary>مع كل أمر ملحقه؛ بلا بنوده</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionContractChanges")]
        public async Task<ActionResult<PagedResultDto<SupervisionContractChangeDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionContractChangesQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionContractChangeDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionContractChangeByIdQuery(id)));

        /// <summary>ما يحتاجه النموذج: أرقام العقد الآن، وحدّه، وبنوده، وما ليس فيه من جدول الكميات. 400 إن لم يقبل العقد أمراً</summary>
        [HttpGet("Form/{contractId:int}")]
        [Authorize(Policy = "AnySupervisionChangeWrite")]
        public async Task<ActionResult<SupervisionChangeFormDataDto>> Form(int contractId)
            => Ok(await _mediator.Send(new GetSupervisionChangeFormDataQuery(contractId)));

        /// <summary>أثر الأمر أثناء تعبئة النموذج، بلا حفظ؛ تجاوز الحد في problem لا في الخطأ</summary>
        [HttpPost("Preview")]
        [Authorize(Policy = "AnySupervisionChangeWrite")]
        public async Task<ActionResult<SupervisionChangePreviewDto>> Preview([FromBody] SupervisionContractChangeFormDto dto)
            => Ok(await _mediator.Send(new PreviewSupervisionContractChangeQuery(dto)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionContractChange")]
        public async Task<ActionResult<SupervisionContractChangeDto>> Create([FromBody] SupervisionContractChangeFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionContractChangeCommand(dto)));

        /// <summary>المسودة أو المرفوض</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionContractChange")]
        public async Task<ActionResult<SupervisionContractChangeDto>> Update(int id, [FromBody] SupervisionContractChangeFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionContractChangeCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionContractChange")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionContractChangeCommand(id));
            return Ok(new { message = "حُذف أمر التغيير" });
        }

        // ════════════════════ الملحق ════════════════════

        [HttpGet("Annexes/Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionContractAnnexDto>> GetAnnex(int id)
            => Ok(await _mediator.Send(new GetSupervisionContractAnnexByIdQuery(id)));

        /// <summary>عن أمر معتمد يغيّر قيمة العقد أو مدته؛ ملحق واحد لكل أمر</summary>
        [HttpPost("Annexes/Create")]
        [Authorize(Policy = "CreateSupervisionContractChange")]
        public async Task<ActionResult<SupervisionContractAnnexDto>> CreateAnnex([FromBody] SupervisionContractAnnexFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionContractAnnexCommand(dto)));

        /// <summary>المسودة أو المرفوض</summary>
        [HttpPut("Annexes/Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionContractChange")]
        public async Task<ActionResult<SupervisionContractAnnexDto>> UpdateAnnex(int id, [FromBody] SupervisionContractAnnexFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionContractAnnexCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات</summary>
        [HttpDelete("Annexes/Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionContractChange")]
        public async Task<IActionResult> DeleteAnnex(int id)
        {
            await _mediator.Send(new DeleteSupervisionContractAnnexCommand(id));
            return Ok(new { message = "حُذف ملحق العقد" });
        }
    }
}

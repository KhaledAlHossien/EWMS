using API.Uploads;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.Create;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.Delete;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.ImportLines;
using Application.Features.EngineeringSupervision.PriceMatches.Commands.Update;
using Application.Features.EngineeringSupervision.PriceMatches.Queries.GetAll;
using Application.Features.EngineeringSupervision.PriceMatches.Queries.GetById;
using Application.Features.EngineeringSupervision.PriceMatches.Queries.GetTemplate;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — مطابقة الأعمال المنفذة بالكشوف (PC_04_01): ما يُحسم من المقاول وما يُضاف له. تُرسل للتوقيع من
    /// SupervisionDocuments/Submit بعد إغلاق ملاحظات العقد، وعندها تُجمَّد أرقامها.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionPriceMatches")]
    [Authorize]
    public class SupervisionPriceMatchesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionPriceMatchesController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionPriceMatches")]
        public async Task<ActionResult<PagedResultDto<SupervisionPriceMatchDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionPriceMatchesQuery(filter)));

        /// <summary>allItems=true لشاشة الإدخال: كل بنود العقد (id = 0 لما ليس في المطابقة)</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionPriceMatchDto>> Get(int id, [FromQuery] bool allItems = false)
            => Ok(await _mediator.Send(new GetSupervisionPriceMatchByIdQuery(id, allItems)));

        /// <summary>لعقد له بنود وتقرير كميات مؤرشف. بلا lines تُضاف البنود المنفَّذة وتنتظر كميات الكشوف</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionPriceMatch")]
        public async Task<ActionResult<SupervisionPriceMatchDto>> Create([FromBody] SupervisionPriceMatchFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionPriceMatchCommand(dto)));

        /// <summary>المسودة أو المرفوضة. lines كميات الكشوف كاملة، وnull = بلا تغيير</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionPriceMatch")]
        public async Task<ActionResult<SupervisionPriceMatchDto>> Update(int id, [FromBody] SupervisionPriceMatchFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionPriceMatchCommand(id, dto)));

        /// <summary>‎.xlsx ببنود العقد كلها وكمياتها المعتمدة وأسعارها، ليُملأ عمود الكشوف ثم يُستورد</summary>
        [HttpGet("Template/{id:int}")]
        [Authorize(Policy = "ViewSupervisionPriceMatches")]
        public async Task<IActionResult> Template(int id)
        {
            var file = await _mediator.Send(new GetSupervisionPriceMatchTemplateQuery(id));
            return File(file.Content, file.ContentType, file.FileName);
        }

        /// <summary>
        /// ملف ‎.xlsx (حقل file) تحل كمياته محل كميات الكشوف كلها: القالب، أو جدول النموذج PC_04_01 بعناوينه.
        /// dryRun=true معاينة بلا حفظ؛ false يحفظ الملف كاملاً أو يرفضه (400). amount في النتيجة = قيمة الكشوف بأسعار العقد.
        /// </summary>
        [HttpPost("ImportLines/{id:int}")]
        [Authorize(Policy = "EditSupervisionPriceMatch")]
        [RequestSizeLimit(ExcelUpload.MaxRequestBytes)]
        public async Task<ActionResult<SupervisionItemsImportReportDto>> ImportLines(int id, IFormFile? file, [FromQuery] bool dryRun = true)
            => Ok(await _mediator.Send(new ImportSupervisionPriceMatchLinesCommand(id, await ExcelUpload.ReadAsync(file), dryRun)));

        /// <summary>مسودة أو مرفوضة بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionPriceMatch")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionPriceMatchCommand(id));
            return Ok(new { message = "حُذفت مطابقة الكشوف" });
        }
    }
}

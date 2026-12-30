using API.Uploads;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Quantities.Commands.Create;
using Application.Features.EngineeringSupervision.Quantities.Commands.Delete;
using Application.Features.EngineeringSupervision.Quantities.Commands.ImportLines;
using Application.Features.EngineeringSupervision.Quantities.Commands.Update;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetAll;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetById;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetPick;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetSummary;
using Application.Features.EngineeringSupervision.Quantities.Queries.GetTemplate;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — محاضر حصر الكميات (P_04، النوع 5): مسودة ببنودها (كتابةً أو من Excel) أو بنسبتها المكتوبة وحدها ← صورة موقّعة ←
    /// أرشفة (SupervisionDocuments/Archive) تدخلها في المنفَّذ من العقد. ومعها الحصر الفعلي بعد انتهاء الأعمال (PC_03_02، النوع 42):
    /// بلجنته، ويُرسل للتوقيع (SupervisionDocuments/Submit) ثم يُؤرشف.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionQuantityReports")]
    [Authorize]
    public class SupervisionQuantityReportsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionQuantityReportsController(IMediator mediator) => _mediator = mediator;

        /// <summary>محاضر الحصر والحصر الفعلي؛ kind=5 أو 42 لأحدهما</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionQuantities")]
        public async Task<ActionResult<PagedResultDto<SupervisionQuantityReportDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionQuantityReportsQuery(filter)));

        /// <summary>allItems=true لشاشة الإدخال: كل بنود العقد بما نُفّذ منها قبله (id = 0 لما لم يُكتب)</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionQuantityReportDto>> Get(int id, [FromQuery] bool allItems = false)
            => Ok(await _mediator.Send(new GetSupervisionQuantityReportByIdQuery(id, allItems)));

        /// <summary>محاضر العقد المؤرشفة (رقمها وفترتها فقط) لنموذجي مطابقة الكشوف ومطابقة المواد، ولو بلا صلاحية عرض الكميات</summary>
        [HttpGet("Pick/{contractId:int}")]
        [Authorize(Policy = "AnySupervisionQuantityReportPick")]
        public async Task<ActionResult<List<SupervisionDocumentPickDto>>> Pick(int contractId)
            => Ok(await _mediator.Send(new GetSupervisionQuantityReportPickQuery(contractId)));

        /// <summary>المنفَّذ والباقي من كل بند في العقد حتى آخر محضر مؤرشف</summary>
        [HttpGet("Summary/{contractId:int}")]
        [Authorize(Policy = "ViewSupervisionQuantities")]
        public async Task<ActionResult<SupervisionQuantitySummaryDto>> Summary(int contractId)
            => Ok(await _mediator.Send(new GetSupervisionQuantitySummaryQuery(contractId)));

        /// <summary>kind=5 محضر حصر (الافتراضي)، أو 42 حصر فعلي بأعضاء لجنته لعقد انتهت أعماله</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionQuantityReport")]
        public async Task<ActionResult<SupervisionQuantityReportDto>> Create([FromBody] SupervisionQuantityReportFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionQuantityReportCommand(dto)));

        /// <summary>المسودة أو المرفوض. lines القائمة كاملة، وnull = بلا تغيير</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionQuantityReport")]
        public async Task<ActionResult<SupervisionQuantityReportDto>> Update(int id, [FromBody] SupervisionQuantityReportFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionQuantityReportCommand(id, dto)));

        /// <summary>‎.xlsx ببنود العقد كلها وما كُتب منها في المحضر، ليُملأ ثم يُستورد</summary>
        [HttpGet("Template/{id:int}")]
        [Authorize(Policy = "ViewSupervisionQuantities")]
        public async Task<IActionResult> Template(int id)
        {
            var file = await _mediator.Send(new GetSupervisionQuantityTemplateQuery(id));
            return File(file.Content, file.ContentType, file.FileName);
        }

        /// <summary>
        /// ملف ‎.xlsx (حقل file) تحل كمياته محل بنود المحضر كلها: القالب، أو جدول النموذج P_04 بعناوينه.
        /// dryRun=true معاينة بلا حفظ؛ false يحفظ الملف كاملاً أو يرفضه (400).
        /// </summary>
        [HttpPost("ImportLines/{id:int}")]
        [Authorize(Policy = "EditSupervisionQuantityReport")]
        [RequestSizeLimit(ExcelUpload.MaxRequestBytes)]
        public async Task<ActionResult<SupervisionItemsImportReportDto>> ImportLines(int id, IFormFile? file, [FromQuery] bool dryRun = true)
            => Ok(await _mediator.Send(new ImportSupervisionQuantityLinesCommand(id, await ExcelUpload.ReadAsync(file), dryRun)));

        /// <summary>مسودة بلا مرفقات ولا تقوم عليها مطابقة مواد أو كشوف</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionQuantityReport")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionQuantityReportCommand(id));
            return Ok(new { message = "حُذف محضر الحصر" });
        }
    }
}

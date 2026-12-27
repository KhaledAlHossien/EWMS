using API.Uploads;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Materials.Commands.Create;
using Application.Features.EngineeringSupervision.Materials.Commands.Delete;
using Application.Features.EngineeringSupervision.Materials.Commands.ImportLines;
using Application.Features.EngineeringSupervision.Materials.Commands.Update;
using Application.Features.EngineeringSupervision.Materials.Queries.GetAll;
using Application.Features.EngineeringSupervision.Materials.Queries.GetById;
using Application.Features.EngineeringSupervision.Materials.Queries.GetTemplate;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — تقارير مطابقة مواد المستودع (P_05، النوع 7): ما سحبه المقاول مقابل ما نفّذه وأعاده، وأرشفتها من
    /// SupervisionDocuments/Archive. ومعها مطابقة المواد والمستودعات بعد انتهاء الأعمال (PC_04_02، النوع 44): تُرسل للتوقيع من Submit.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionMaterialReports")]
    [Authorize]
    public class SupervisionMaterialReportsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionMaterialReportsController(IMediator mediator) => _mediator = mediator;

        /// <summary>النوعان معاً؛ kind=7 أو 44 لأحدهما</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionMaterials")]
        public async Task<ActionResult<PagedResultDto<SupervisionMaterialReportDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionMaterialReportsQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionMaterialReportDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionMaterialReportByIdQuery(id)));

        /// <summary>kind=7 مطابقة أثناء التنفيذ (الافتراضي)، أو 44 المطابقة الختامية لعقد انتهت أعماله</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionMaterialReport")]
        public async Task<ActionResult<SupervisionMaterialReportDto>> Create([FromBody] SupervisionMaterialReportFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionMaterialReportCommand(dto)));

        /// <summary>المسودة أو المرفوض. lines القائمة كاملة بترتيبها، وnull = بلا تغيير</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionMaterialReport")]
        public async Task<ActionResult<SupervisionMaterialReportDto>> Update(int id, [FromBody] SupervisionMaterialReportFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionMaterialReportCommand(id, dto)));

        /// <summary>‎.xlsx بمواد التقرير، أو بسطر مثال إن كان فارغاً</summary>
        [HttpGet("Template/{id:int}")]
        [Authorize(Policy = "ViewSupervisionMaterials")]
        public async Task<IActionResult> Template(int id)
        {
            var file = await _mediator.Send(new GetSupervisionMaterialTemplateQuery(id));
            return File(file.Content, file.ContentType, file.FileName);
        }

        /// <summary>
        /// ملف ‎.xlsx (حقل file) تحل مواده محل مواد التقرير كلها: القالب، أو جدول النموذج P_05 بعناوينه.
        /// dryRun=true معاينة بلا حفظ؛ false يحفظ الملف كاملاً أو يرفضه (400). amount في النتيجة = قيمة الفروق.
        /// </summary>
        [HttpPost("ImportLines/{id:int}")]
        [Authorize(Policy = "EditSupervisionMaterialReport")]
        [RequestSizeLimit(ExcelUpload.MaxRequestBytes)]
        public async Task<ActionResult<SupervisionItemsImportReportDto>> ImportLines(int id, IFormFile? file, [FromQuery] bool dryRun = true)
            => Ok(await _mediator.Send(new ImportSupervisionMaterialLinesCommand(id, await ExcelUpload.ReadAsync(file), dryRun)));

        /// <summary>مسودة بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionMaterialReport")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionMaterialReportCommand(id));
            return Ok(new { message = "حُذف تقرير المطابقة" });
        }
    }
}

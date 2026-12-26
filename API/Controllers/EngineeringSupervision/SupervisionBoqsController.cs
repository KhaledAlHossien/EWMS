using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Boqs.Commands.Create;
using Application.Features.EngineeringSupervision.Boqs.Commands.Delete;
using Application.Features.EngineeringSupervision.Boqs.Commands.Import;
using Application.Features.EngineeringSupervision.Boqs.Queries.Export;
using Application.Features.EngineeringSupervision.Boqs.Queries.GetById;
using Application.Features.EngineeringSupervision.Boqs.Queries.GetByProject;
using Application.Features.EngineeringSupervision.Boqs.Queries.GetTemplate;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — جدول كميات المشروع: نسخ لا تُعدَّل (كل استيراد أو إدخال نسخة جديدة هي المعمول بها، والعقود تبقى على نسخها).
    /// الأسعار التقديرية لمن يملك ViewSupervisionEstimatedPrices، وإلا null مع pricesHidden.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionBoqs")]
    [Authorize]
    public class SupervisionBoqsController : ControllerBase
    {
        private const long MaxFileBytes = 5 * 1024 * 1024;
        private readonly IMediator _mediator;

        public SupervisionBoqsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("ByProject/{projectId:int}")]
        [Authorize(Policy = "ViewSupervisionBoqs")]
        public async Task<ActionResult<List<SupervisionBoqDto>>> ByProject(int projectId)
            => Ok(await _mediator.Send(new GetSupervisionBoqsQuery(projectId)));

        /// <summary>النسخة ببنودها، ومع كل بند ما تعاقدت عليه العقود منه</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "ViewSupervisionBoqs")]
        public async Task<ActionResult<SupervisionBoqDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionBoqByIdQuery(id)));

        [HttpPost("Create/{projectId:int}")]
        [Authorize(Policy = "ImportSupervisionBoq")]
        public async Task<ActionResult<SupervisionBoqDto>> Create(int projectId, [FromBody] SupervisionBoqFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionBoqCommand(projectId, dto)));

        /// <summary>قالب Excel واحد لجدول الكميات ولبنود العقد</summary>
        [HttpGet("Template")]
        [Authorize(Policy = "AnySupervisionItemsImport")]
        public async Task<IActionResult> Template()
            => Excel(await _mediator.Send(new GetSupervisionItemsTemplateQuery()));

        /// <summary>
        /// ملف ‎.xlsx في حقل file (حتى 5MB و5000 بند). currency: عملة أسعاره (1 دولار، 2 ليرة).
        /// dryRun=true معاينة بلا حفظ؛ false يحفظ الملف كاملاً أو يرفضه (400) إن كان فيه سطر خاطئ.
        /// </summary>
        [HttpPost("Import/{projectId:int}")]
        [Authorize(Policy = "ImportSupervisionBoq")]
        [RequestSizeLimit(MaxFileBytes + 1024 * 1024)]
        public async Task<ActionResult<SupervisionItemsImportReportDto>> Import(int projectId, IFormFile? file, [FromQuery] int currency, [FromQuery] bool dryRun = true)
        {
            if (file == null || file.Length == 0) return BadRequest(new { message = "اختر ملف Excel" });
            if (file.Length > MaxFileBytes) return BadRequest(new { message = "حجم الملف يتجاوز 5MB" });
            await using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;
            return Ok(await _mediator.Send(new ImportSupervisionBoqCommand(projectId, currency, stream, file.FileName, dryRun)));
        }

        /// <summary>Excel يُسجَّل في سجل التقارير. forPricing=true: عمود السعر فارغ ليملأه المقاول ثم يُستورد إلى العقد</summary>
        [HttpGet("Export/{id:int}")]
        [Authorize(Policy = "ExportSupervisionBoq")]
        public async Task<IActionResult> Export(int id, [FromQuery] bool forPricing = false)
            => Excel(await _mediator.Send(new ExportSupervisionBoqQuery(id, forPricing)));

        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionBoq")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionBoqCommand(id));
            return Ok(new { message = "حُذفت النسخة من جدول الكميات" });
        }

        private FileStreamResult Excel(SupervisionFileDto file) => File(file.Content, file.ContentType, file.FileName);
    }
}

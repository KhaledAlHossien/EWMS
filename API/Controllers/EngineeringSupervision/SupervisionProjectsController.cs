using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Projects.Commands.Create;
using Application.Features.EngineeringSupervision.Projects.Commands.Delete;
using Application.Features.EngineeringSupervision.Projects.Commands.Update;
using Application.Features.EngineeringSupervision.Projects.Queries.GetAll;
using Application.Features.EngineeringSupervision.Projects.Queries.GetById;
using Application.Features.EngineeringSupervision.Projects.Queries.GetOptions;
using Application.Features.EngineeringSupervision.Studies.Queries.GetDrawingFile;
using Application.Features.EngineeringSupervision.Studies.Queries.GetPackage;
using Application.Features.EngineeringSupervision.Studies.Queries.GetQualityReportFile;
using Application.Features.EngineeringSupervision.Studies.Queries.GetReady;
using Application.Features.EngineeringSupervision.Studies.Queries.GetScheduleFile;
using Application.Features.EngineeringSupervision.Studies.Queries.GetTimeline;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — مشاريع الإشراف (الحدّ: مشاريع فرعه)، وقائمة الدراسات المسلَّمة الجاهزة للتنفيذ، وملف الدراسة لكل مشروع.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionProjects")]
    [Authorize]
    public class SupervisionProjectsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionProjectsController(IMediator mediator) => _mediator = mediator;

        /// <summary>«جاهز للتنفيذ»: دراسات سُلّمت ولم يُفتح لها مشروع إشراف، بلا كلف ولا مراسلات</summary>
        [HttpGet("ReadyStudies")]
        [Authorize(Policy = "AnySupervisionReadyStudies")]
        public async Task<ActionResult<PagedResultDto<SupervisionReadyStudyDto>>> ReadyStudies([FromQuery] SupervisionReadyStudyFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionReadyStudiesQuery(filter)));

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionProjects")]
        public async Task<ActionResult<PagedResultDto<SupervisionProjectDto>>> GetAll([FromQuery] SupervisionProjectFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionProjectsQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "ViewSupervisionProjects")]
        public async Task<ActionResult<SupervisionProjectDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionProjectByIdQuery(id)));

        /// <summary>قائمة اختيار أو فلتر (أول 50 بالكود): لمن يصفّي بالمشروع ولو لم يرَ صفحة المشاريع</summary>
        [HttpGet("Options")]
        [Authorize(Policy = "AnySupervisionProjectPick")]
        public async Task<ActionResult<List<SupervisionProjectOptionDto>>> Options([FromQuery] string? search, [FromQuery] int? branchId)
            => Ok(await _mediator.Send(new GetSupervisionProjectOptionsQuery(search, branchId)));

        /// <summary>
        /// يُفتح بعد وصول أمر التنفيذ (رقمه وتاريخه إلزاميان). مع studyProjectId تُنسخ هوية المشروع من الدراسة ويُتجاهل ما أُرسل منها؛
        /// وبلا studyProjectId لمشروع قائم تُدخل هويته كلها.
        /// </summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionProject")]
        public async Task<ActionResult<SupervisionProjectDto>> Create([FromBody] SupervisionProjectFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionProjectCommand(dto)));

        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionProject")]
        public async Task<ActionResult<SupervisionProjectDto>> Update(int id, [FromBody] SupervisionProjectFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionProjectCommand(id, dto)));

        /// <summary>1 جارٍ، 2 معلّق، 3 مكتمل، 4 ملغى — المسموح الآن في allowedStatuses</summary>
        [HttpPut("Status/{id:int}")]
        [Authorize(Policy = "ChangeSupervisionProjectStatus")]
        public async Task<ActionResult<SupervisionProjectDto>> Status(int id, [FromBody] SupervisionProjectStatusFormDto dto)
            => Ok(await _mediator.Send(new ChangeSupervisionProjectStatusCommand(id, dto)));

        /// <summary>مشروع بلا جدول كميات ولا عقود ولا مرفقات فقط</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionProject")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionProjectCommand(id));
            return Ok(new { message = "حُذف مشروع الإشراف" });
        }

        // ════════════════════ ملف الدراسة (id = رقم مشروع الإشراف) ════════════════════

        /// <summary>المخططات كما تُطبع وملفاتها، وملفات الجدول الزمني لتنفيذ المشروع، وتقرير ضبط الجودة</summary>
        [HttpGet("Study/{id:int}")]
        [Authorize(Policy = "ViewSupervisionStudyFiles")]
        public async Task<ActionResult<SupervisionStudyPackageDto>> Study(int id)
            => Ok(await _mediator.Send(new GetSupervisionStudyPackageQuery(id)));

        /// <summary>الجدول الزمني تفاعلياً من ملف XML (الشكل نفسه في فرع الدراسات)؛ 404 حين لا ملف XML (hasTimeline = false)</summary>
        [HttpGet("Study/{id:int}/Timeline")]
        [Authorize(Policy = "ViewSupervisionStudyFiles")]
        public async Task<ActionResult<StudyScheduleTimelineDto>> StudyTimeline(int id)
            => Ok(await _mediator.Send(new GetSupervisionStudyTimelineQuery(id)));

        [HttpGet("Study/{id:int}/DrawingFile/{attachmentId:int}")]
        [Authorize(Policy = "ViewSupervisionStudyFiles")]
        public async Task<IActionResult> StudyDrawingFile(int id, int attachmentId, [FromQuery] bool download = false)
            => Content(await _mediator.Send(new GetSupervisionStudyDrawingFileQuery(id, attachmentId)), download);

        /// <summary>kind: 1 PDF، 2 XML</summary>
        [HttpGet("Study/{id:int}/ScheduleFile")]
        [Authorize(Policy = "ViewSupervisionStudyFiles")]
        public async Task<IActionResult> StudyScheduleFile(int id, [FromQuery] int kind = 1, [FromQuery] bool download = false)
            => Content(await _mediator.Send(new GetSupervisionStudyScheduleFileQuery(id, kind)), download);

        [HttpGet("Study/{id:int}/QualityReport")]
        [Authorize(Policy = "ViewSupervisionStudyFiles")]
        public async Task<IActionResult> StudyQualityReport(int id, [FromQuery] bool download = false)
            => Content(await _mediator.Send(new GetSupervisionStudyQualityReportFileQuery(id)), download);

        // تدفق من القرص مع دعم Range؛ ما لا يُعاين في الصفحة يُنزَّل دائماً
        private FileStreamResult Content(SupervisionFileDto file, bool download)
        {
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return download || !file.Previewable
                ? File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true)
                : File(file.Content, file.ContentType, enableRangeProcessing: true);
        }
    }
}

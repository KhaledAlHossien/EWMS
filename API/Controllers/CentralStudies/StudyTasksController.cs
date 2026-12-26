using API.Uploads;
using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Features.CentralStudies.QualityReports.Commands.Upload;
using Application.Features.CentralStudies.Tasks.Commands.Create;
using Application.Features.CentralStudies.Tasks.Commands.Delete;
using Application.Features.CentralStudies.Tasks.Commands.Update;
using Application.Features.CentralStudies.Tasks.Commands.UpdateProgress;
using Application.Features.CentralStudies.Tasks.Queries.GetById;
using Application.Features.CentralStudies.Tasks.Queries.GetByProject;
using Application.Features.CentralStudies.Tasks.Queries.GetByStage;
using Application.Features.CentralStudies.Tasks.Queries.GetMine;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>مهام مراحل المشاريع (منفصلة عن لوحة المهام): الإسناد لقسم مشارك أو مكتب منه أو عضو في الفريق</summary>
    [ApiController]
    [Route("api/StudyTasks")]
    [Authorize]
    public class StudyTasksController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyTasksController(IMediator mediator) => _mediator = mediator;

        [HttpGet("ByStage/{stageId}")]
        [Authorize(Policy = "ViewStudyProjects")]
        public async Task<ActionResult<List<StageTaskDto>>> ByStage(int stageId)
            => Ok(await _mediator.Send(new GetStudyTasksQuery(stageId)));

        /// <summary>كل مهام المشروع في طلب واحد (لمخطط Gantt): بترتيب المرحلة ثم البدء المخطط، والأعلام كما في ByStage</summary>
        [HttpGet("ByProject/{projectId}")]
        [Authorize(Policy = "ViewStudyProjects")]
        public async Task<ActionResult<List<StageTaskDto>>> ByProject(int projectId)
        {
            var result = await _mediator.Send(new GetStudyProjectTasksQuery(projectId));
            // الرد قائمة كما هو؛ العدد الكلي وما إن كان مقطوعاً (الحد 2000 مهمة) في الترويسة
            Response.Headers["X-Total-Count"] = result.Total.ToString();
            Response.Headers["X-Truncated"] = result.Truncated ? "true" : "false";
            return Ok(result.Items);
        }

        /// <summary>لمن يرى مشاريع فرعه، أو للمكلَّف بها</summary>
        [HttpGet("Get/{id}")]
        [Authorize(Policy = "AnyStudyTaskView")]
        public async Task<ActionResult<StageTaskDto>> Get(int id) => Ok(await _mediator.Send(new GetStudyTaskQuery(id)));

        /// <summary>مهامي: المسندة إليّ أو إلى مكتبي أو قسمي (openOnly = غير المنجزة)</summary>
        [HttpGet("My")]
        [Authorize(Policy = "UpdateStudyTaskProgress")]
        public async Task<ActionResult<PagedResultDto<StageTaskDto>>> My([FromQuery] bool openOnly = true,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
            => Ok(await _mediator.Send(new GetMyStudyTasksQuery(openOnly, page, pageSize)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyTask")]
        public async Task<ActionResult<StageTaskDto>> Create([FromBody] StudyTaskFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyTaskCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyTask")]
        public async Task<ActionResult<StageTaskDto>> Update(int id, [FromBody] StudyTaskFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyTaskCommand(id, dto)));

        /// <summary>تعديل تاريخ نهاية المهمة المخطط بسبب (مهمة غير منجزة، لمن يعدّل مهام المرحلة)</summary>
        [HttpPut("EndDate/{id}")]
        [Authorize(Policy = "EditStudyTask")]
        public async Task<ActionResult<StageTaskDto>> ChangeEndDate(int id, [FromBody] StudyEndDateFormDto dto)
            => Ok(await _mediator.Send(new Application.Features.CentralStudies.Tasks.Commands.ChangeEndDate.ChangeStudyTaskEndDateCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyTask")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyTaskCommand(id));
            return Ok(new { message = "تم حذف المهمة" });
        }

        /// <summary>
        /// QualityReport/{id}: المكلَّف بمهمة «رفع تقرير ضبط الجودة» الإلزامية يرفع التقرير PDF أو يستبدله (multipart/form-data، حقل ملف واحد file).
        /// يُفحص كل شيء قبل استقبال الملف، والرفع يكمل المهمة (100%). يعيد المهمة بعد الرفع
        /// </summary>
        [HttpPost("QualityReport/{id}")]
        [Authorize(Policy = "UpdateStudyTaskProgress")]
        [DisableRequestSizeLimit]
        [DisableFormValueModelBinding]
        public async Task<ActionResult<StageTaskDto>> UploadQualityReport(int id, CancellationToken ct)
            => Ok(await _mediator.Send(new UploadStudyQualityReportCommand(id, new MultipartUploadReader(Request)), ct));

        /// <summary>المكلَّف يحدّث النسبة والحالة (منجزة = 100%)</summary>
        [HttpPut("Progress/{id}")]
        [Authorize(Policy = "UpdateStudyTaskProgress")]
        public async Task<ActionResult<StageTaskDto>> Progress(int id, [FromBody] StudyTaskProgressDto dto)
            => Ok(await _mediator.Send(new UpdateStudyTaskProgressCommand(id, dto)));
    }
}

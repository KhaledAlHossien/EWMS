using Application.DTOs.Request;
using Application.DTOs.Response;
using Application.Features.CentralStudies.ActivityLogs.Queries.GetByProject;
using Application.Features.CentralStudies.ActivityLogs.Queries.GetByRequest;
using Application.Features.CentralStudies.Projects.Commands.ConfirmHandover;
using Application.Features.CentralStudies.Projects.Commands.AddDepartment;
using Application.Features.CentralStudies.Projects.Commands.AddMember;
using Application.Features.CentralStudies.Projects.Commands.Cancel;
using Application.Features.CentralStudies.Projects.Commands.Create;
using Application.Features.CentralStudies.Projects.Commands.Delete;
using Application.Features.CentralStudies.Projects.Commands.Reactivate;
using Application.Features.CentralStudies.Projects.Commands.RemoveDepartment;
using Application.Features.CentralStudies.Projects.Commands.RemoveMember;
using Application.Features.CentralStudies.Archives.Commands.Confirm;
using Application.Features.CentralStudies.Archives.Queries.Get;
using Application.Features.CentralStudies.Projects.Commands.ApproveQuality;
using Application.Features.CentralStudies.Projects.Commands.ApproveQualityAsBranchHead;
using Application.Features.CentralStudies.Projects.Commands.ReturnQualityAsBranchHead;
using Application.Features.CentralStudies.Projects.Commands.ReferToQuality;
using Application.Features.CentralStudies.Projects.Commands.ReturnFromQuality;
using Application.Features.CentralStudies.Projects.Commands.Update;
using Application.Features.CentralStudies.Projects.Queries.GetById;
using Application.Features.CentralStudies.Projects.Queries.Search;
using Application.Features.CentralStudies.QualityReports.Commands.Upload;
using Application.Features.CentralStudies.QualityReports.Queries.GetFile;
using Application.Features.CentralStudies.Schedules.Commands.Approve;
using Application.Features.CentralStudies.Schedules.Commands.Return;
using Application.Features.CentralStudies.Schedules.Commands.Submit;
using Application.Features.CentralStudies.Schedules.Commands.Upload;
using Application.Features.CentralStudies.Schedules.Queries.GetFile;
using Application.Features.CentralStudies.Schedules.Queries.GetTimeline;
using Application.Features.CentralStudies.Stages.Commands.Close;
using Application.Features.CentralStudies.Stages.Commands.Create;
using Application.Features.CentralStudies.Stages.Commands.Delete;
using Application.Features.CentralStudies.Stages.Commands.Reopen;
using Application.Features.CentralStudies.Stages.Commands.Reorder;
using Application.Features.CentralStudies.Stages.Commands.Update;
using Application.Features.CentralStudies.Stages.Queries.GetByProject;
using Application.Features.CentralStudies.Tasks.Commands.Create;
using Application.Features.CentralStudies.Tasks.Commands.Delete;
using Application.Features.CentralStudies.Tasks.Commands.Update;
using Application.Features.CentralStudies.Tasks.Commands.UpdateProgress;
using Application.Features.CentralStudies.Tasks.Queries.GetById;
using Application.Features.CentralStudies.Tasks.Queries.GetByProject;
using Application.Features.CentralStudies.Tasks.Queries.GetByStage;
using Application.Features.CentralStudies.Tasks.Queries.GetMine;
using API.Uploads;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    /// <summary>
    /// مشاريع الدراسات: المشروع وأقسامه المشاركة وفريقه وخطواته حتى الطباعة والأرشفة وتسليم المشروع، وسجله. حدّ الصلاحيات: مشاريع فرعه.
    /// </summary>
    [ApiController]
    [Route("api/StudyProjects")]
    [Authorize]
    public class StudyProjectsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyProjectsController(IMediator mediator) => _mediator = mediator;

        /// <summary>بحث: status، search (الكود أو الاسم)، branchId، from، to (البدء المخطط)، page، pageSize</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewStudyProjects")]
        public async Task<ActionResult<PagedResultDto<StudyProjectDto>>> GetAll([FromQuery] StudyDocumentFilterDto filter)
            => Ok(await _mediator.Send(new SearchStudyProjectsQuery(filter)));

        /// <summary>المشروع مع الأقسام والأعضاء والمراحل (ونسب التقدم) والسلسلة وتواقيع تسليم المشروع</summary>
        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewStudyProjects")]
        public async Task<ActionResult<StudyProjectDto>> Get(int id) => Ok(await _mediator.Send(new GetStudyProjectQuery(id)));

        /// <summary>من أمر بدء معتمد (المركزية): تُنشأ المراحل من أنواع المراحل الفعّالة لمسار المركزية ويُضاف القسم المختص مشاركاً</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyProject")]
        public async Task<ActionResult<StudyProjectDto>> Create([FromBody] StudyProjectFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyProjectCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyProject")]
        public async Task<ActionResult<StudyProjectDto>> Update(int id, [FromBody] StudyProjectFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyProjectCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyProject")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyProjectCommand(id));
            return Ok(new { message = "تم حذف المشروع" });
        }

        [HttpPut("Cancel/{id}")]
        [Authorize(Policy = "CancelStudyDocuments")]
        public async Task<ActionResult<StudyProjectDto>> Cancel(int id, [FromBody] StudyCancelDto dto)
            => Ok(await _mediator.Send(new CancelStudyProjectCommand(id, dto.Reason)));

        [HttpPut("Reactivate/{id}")]
        [Authorize(Policy = "CancelStudyDocuments")]
        public async Task<ActionResult<StudyProjectDto>> Reactivate(int id)
            => Ok(await _mediator.Send(new ReactivateStudyProjectCommand(id)));

        // ════════ خطوة ضبط الجودة الإلزامية ════════

        /// <summary>بعد إغلاق كل مراحل العمل: يحيله من يديرها (إدارة المشاريع، أو التنسيق والارتباط في الفرع الجغرافي) إلى ضبط الجودة</summary>
        [HttpPut("ReferToQuality/{id}")]
        [Authorize(Policy = "EditStudyProject")]
        public async Task<ActionResult<StudyProjectDto>> ReferToQuality(int id)
            => Ok(await _mediator.Send(new ReferStudyProjectToQualityCommand(id)));

        /// <summary>قسم ضبط الجودة يعتمد خطوته بتوقيعه بعد إغلاق مراحله، فينتظر المشروع توقيع رئيس الفرع (2026-12-12)</summary>
        [HttpPut("QualityApprove/{id}")]
        [Authorize(Policy = "SignStudyAsQualityControl")]
        public async Task<ActionResult<StudyProjectDto>> QualityApprove(int id)
            => Ok(await _mediator.Send(new ApproveStudyProjectQualityCommand(id)));

        /// <summary>قسم ضبط الجودة يعيد المشروع إلى الأقسام بسبب</summary>
        [HttpPut("QualityReturn/{id}")]
        [Authorize(Policy = "SignStudyAsQualityControl")]
        public async Task<ActionResult<StudyProjectDto>> QualityReturn(int id, [FromBody] StudyQualityReturnDto dto)
            => Ok(await _mediator.Send(new ReturnStudyProjectFromQualityCommand(id, dto.Reason)));

        /// <summary>رئيس الفرع يوقّع اعتماد ضبط الجودة بالموافقة (المساران): ينتقل المشروع إلى مخطط التنفيذ الزمني</summary>
        [HttpPut("QualityBranchHead/{id}/Approve")]
        [Authorize(Policy = "SignStudyAsBranchHead")]
        public async Task<ActionResult<StudyProjectDto>> QualityBranchHeadApprove(int id)
            => Ok(await _mediator.Send(new ApproveStudyProjectQualityAsBranchHeadCommand(id)));

        /// <summary>رئيس الفرع يعيد اعتماد ضبط الجودة بسبب: يعود المشروع إلى ضبط الجودة</summary>
        [HttpPut("QualityBranchHead/{id}/Return")]
        [Authorize(Policy = "SignStudyAsBranchHead")]
        public async Task<ActionResult<StudyProjectDto>> QualityBranchHeadReturn(int id, [FromBody] StudyQualityReturnDto dto)
            => Ok(await _mediator.Send(new ReturnStudyProjectQualityAsBranchHeadCommand(id, dto.Reason)));

        /// <summary>
        /// ملف تقرير ضبط الجودة (PDF، يُعرض داخل الصفحة أو يُنزَّل بـ download=true) — لصاحب الرؤية الكاملة للمشروع ولقسم ضبط الجودة
        /// ولمن يرى صفحة الطباعة والأرشفة. المعرّف من StudyProjects/Get (QualityReports) أو مهمة رفع التقرير أو صفحة الأرشفة (QualityReport)
        /// </summary>
        [HttpGet("QualityReport/{reportId}")]
        [Authorize(Policy = "AnyStudyQualityReportView")]
        public async Task<IActionResult> QualityReport(int reportId, [FromQuery] bool download = false)
        {
            var file = await _mediator.Send(new GetStudyQualityReportFileQuery(reportId));
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return download
                ? File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true)
                : File(file.Content, file.ContentType, enableRangeProcessing: true);
        }

        // ════════ خطوة مخطط التنفيذ الزمني الإلزامية (بعد ضبط الجودة) ════════

        /// <summary>
        /// Schedule/{id}/Upload?kind=1|2 (1 PDF مطلوب، 2 XML اختياري من Primavera P6 أو MS Project) مع جسم multipart/form-data فيه حقل ملف واحد (file).
        /// يُفحص المشروع والصلاحية قبل استقبال الملف، والملف يُقرأ تدفقاً. يعيد تفاصيل المشروع (ScheduleFiles والأعلام).
        /// </summary>
        [HttpPost("Schedule/{id}/Upload")]
        [Authorize(Policy = "UploadStudyExecutionSchedule")]
        [DisableRequestSizeLimit]
        [DisableFormValueModelBinding]
        public async Task<ActionResult<StudyProjectDto>> UploadSchedule(int id, [FromQuery] int kind, CancellationToken ct)
            => Ok(await _mediator.Send(new UploadStudyScheduleFileCommand(id, kind, new MultipartUploadReader(Request)), ct));

        /// <summary>تأكيد رفع المخطط بعد رفع ملف PDF: ينتقل المشروع إلى الخطوة 4 وتبدأ تواقيع اعتماده</summary>
        [HttpPut("Schedule/{id}/Submit")]
        [Authorize(Policy = "UploadStudyExecutionSchedule")]
        public async Task<ActionResult<StudyProjectDto>> SubmitSchedule(int id)
            => Ok(await _mediator.Send(new SubmitStudyScheduleCommand(id)));

        /// <summary>
        /// الموقّع الذي حان دوره يوافق على المخطط المؤكَّد بسطره (المركزية: إدارة التصميم ← إدارة المشاريع ← رئيس الفرع؛ الجغرافي:
        /// ضبط الجودة ← التنسيق والارتباط ← إدارة المشاريع ← رئيس الفرع). اكتمال التواقيع = الطباعة والأرشفة
        /// </summary>
        [HttpPut("Schedule/{id}/Approve")]
        [Authorize(Policy = "AnyStudySign")]
        public async Task<ActionResult<StudyProjectDto>> ApproveSchedule(int id)
            => Ok(await _mediator.Send(new ApproveStudyScheduleCommand(id)));

        /// <summary>الموقّع الذي حان دوره يرفض المخطط بسبب: يعود المشروع إلى الخطوة 3 وتبدأ التواقيع من أولها بعد التأكيد التالي</summary>
        [HttpPut("Schedule/{id}/Return")]
        [Authorize(Policy = "AnyStudySign")]
        public async Task<ActionResult<StudyProjectDto>> ReturnSchedule(int id, [FromBody] StudyScheduleReturnDto dto)
            => Ok(await _mediator.Send(new ReturnStudyScheduleCommand(id, dto.Reason)));

        /// <summary>المخطط مقروءاً من ملف XML (المهام وتسلسلها وتواريخها وارتباطاتها) للعرض التفاعلي</summary>
        [HttpGet("Schedule/{id}/Timeline")]
        [Authorize(Policy = "ViewStudyProjects")]
        public async Task<ActionResult<StudyScheduleTimelineDto>> ScheduleTimeline(int id)
            => Ok(await _mediator.Send(new GetStudyScheduleTimelineQuery(id)));

        /// <summary>Schedule/{id}/File?kind=1|2[&amp;download=true]: الـ PDF يُعرض داخل الصفحة، والـ XML يُنزَّل دائماً</summary>
        [HttpGet("Schedule/{id}/File")]
        [Authorize(Policy = "ViewStudyProjects")]
        public async Task<IActionResult> ScheduleFile(int id, [FromQuery] int kind, [FromQuery] bool download = false)
        {
            var file = await _mediator.Send(new GetStudyScheduleFileQuery(id, kind));
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return download || !file.Previewable
                ? File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true)
                : File(file.Content, file.ContentType, enableRangeProcessing: true);
        }

        // ════════ الطباعة والأرشفة ثم تسليم المشروع ════════

        /// <summary>
        /// صفحة الطباعة والأرشفة: مخططات المشروع كلها بملفاتها (Previewable = يُطبع من المتصفح، والباقي يُنزَّل) — لمن يرى المخططات
        /// ولمكتب الطباعة والأرشفة. الملفات نفسها من StudyAttachments/Get/{id}.
        /// </summary>
        [HttpGet("Archive/{id}")]
        [Authorize(Policy = "AnyStudyArchiveView")]
        public async Task<ActionResult<StudyProjectArchiveDto>> Archive(int id)
            => Ok(await _mediator.Send(new GetStudyProjectArchiveQuery(id)));

        /// <summary>«تمّت الطباعة والأرشفة» بعد اعتماد مخطط التنفيذ الزمني: تُقفل المخططات، ويُشعَر من يؤكد تسليم المشروع</summary>
        [HttpPut("Archive/{id}/Confirm")]
        [Authorize(Policy = "ArchiveStudyProjectDrawings")]
        public async Task<ActionResult<StudyProjectArchiveDto>> ConfirmArchive(int id)
            => Ok(await _mediator.Send(new ConfirmStudyProjectArchiveCommand(id)));

        /// <summary>تأكيد تسليم المشروع بعد الطباعة والأرشفة (الديوان أو التنسيق والارتباط، أي مسار): يكتمل المشروع. لا رفض</summary>
        [HttpPut("Handover/{id}/Confirm")]
        [Authorize(Policy = "ConfirmStudyProjectHandover")]
        public async Task<ActionResult<StudyProjectDto>> ConfirmHandover(int id)
            => Ok(await _mediator.Send(new ConfirmStudyProjectHandoverCommand(id)));

        // ════════ الأقسام المشاركة والفريق ════════

        [HttpPost("Departments/{projectId}")]
        [Authorize(Policy = "AddStudyProjectDepartment")]
        public async Task<ActionResult<StudyProjectDto>> AddDepartment(int projectId, [FromBody] ProjectDepartmentFormDto dto)
            => Ok(await _mediator.Send(new AddStudyProjectDepartmentCommand(projectId, dto.DepartmentId)));

        /// <summary>projectDepartmentId = Id المشاركة (Departments[].Id في تفاصيل المشروع)</summary>
        [HttpDelete("Departments/{projectDepartmentId}")]
        [Authorize(Policy = "RemoveStudyProjectDepartment")]
        public async Task<ActionResult<StudyProjectDto>> RemoveDepartment(int projectDepartmentId)
            => Ok(await _mediator.Send(new RemoveStudyProjectDepartmentCommand(projectDepartmentId)));

        /// <summary>رئيس القسم المشارك يعيّن موظفاً من قسمه</summary>
        [HttpPost("Members/{projectDepartmentId}")]
        [Authorize(Policy = "AddStudyProjectMember")]
        public async Task<ActionResult<StudyProjectDto>> AddMember(int projectDepartmentId, [FromBody] ProjectMemberFormDto dto)
            => Ok(await _mediator.Send(new AddStudyProjectMemberCommand(projectDepartmentId, dto)));

        [HttpDelete("Members/{projectDepartmentId}/{userId}")]
        [Authorize(Policy = "RemoveStudyProjectMember")]
        public async Task<ActionResult<StudyProjectDto>> RemoveMember(int projectDepartmentId, int userId)
            => Ok(await _mediator.Send(new RemoveStudyProjectMemberCommand(projectDepartmentId, userId)));

        /// <summary>سجل الدراسة كاملاً (من الطلب حتى الآن)</summary>
        [HttpGet("ActivityLog/{id}")]
        [Authorize(Policy = "ViewStudyActivityLog")]
        public async Task<ActionResult<PagedResultDto<StudyActivityLogDto>>> ActivityLog(int id,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
            => Ok(await _mediator.Send(new GetProjectActivityLogQuery(id, page, pageSize)));
    }

    /// <summary>مراحل المشاريع: متتالية، تغلقها إدارة المشاريع بالترتيب (CloseStudyStage)</summary>
    [ApiController]
    [Route("api/StudyStages")]
    [Authorize]
    public class StudyStagesController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyStagesController(IMediator mediator) => _mediator = mediator;

        [HttpGet("ByProject/{projectId}")]
        [Authorize(Policy = "ViewStudyProjects")]
        public async Task<ActionResult<List<ProjectStageDto>>> ByProject(int projectId)
            => Ok(await _mediator.Send(new GetStudyStagesQuery(projectId)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyStage")]
        public async Task<ActionResult<ProjectStageDto>> Create([FromBody] StudyStageFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyStageCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyStage")]
        public async Task<ActionResult<ProjectStageDto>> Update(int id, [FromBody] StudyStageFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyStageCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyStage")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyStageCommand(id));
            return Ok(new { message = "تم حذف المرحلة" });
        }

        /// <summary>كل مراحل المشروع بالترتيب الجديد (المغلقة تبقى قبل المفتوحة)</summary>
        [HttpPut("Reorder/{projectId}")]
        [Authorize(Policy = "EditStudyStage")]
        public async Task<ActionResult<List<ProjectStageDto>>> Reorder(int projectId, [FromBody] ReorderStudyStagesDto dto)
            => Ok(await _mediator.Send(new ReorderStudyStagesCommand(projectId, dto.StageIds)));

        /// <summary>تُغلق بعد إغلاق ما قبلها وإنجاز كل مهامها</summary>
        [HttpPut("Close/{id}")]
        [Authorize(Policy = "CloseStudyStage")]
        public async Task<ActionResult<ProjectStageDto>> Close(int id) => Ok(await _mediator.Send(new CloseStudyStageCommand(id)));

        /// <summary>يُعاد فتح آخر مرحلة مغلقة فقط (لا مراحل المستندات)</summary>
        [HttpPut("Reopen/{id}")]
        [Authorize(Policy = "CloseStudyStage")]
        public async Task<ActionResult<ProjectStageDto>> Reopen(int id) => Ok(await _mediator.Send(new ReopenStudyStageCommand(id)));
    }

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

    /// <summary>سجل الدراسة من الطلب</summary>
    [ApiController]
    [Route("api/StudyActivityLogs")]
    [Authorize]
    public class StudyActivityLogsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyActivityLogsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("ByRequest/{requestId}")]
        [Authorize(Policy = "ViewStudyActivityLog")]
        public async Task<ActionResult<PagedResultDto<StudyActivityLogDto>>> ByRequest(int requestId,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
            => Ok(await _mediator.Send(new GetStudyActivityLogQuery(requestId, page, pageSize)));
    }
}

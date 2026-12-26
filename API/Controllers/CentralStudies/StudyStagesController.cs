using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Stages.Commands.Close;
using Application.Features.CentralStudies.Stages.Commands.Create;
using Application.Features.CentralStudies.Stages.Commands.Delete;
using Application.Features.CentralStudies.Stages.Commands.Reopen;
using Application.Features.CentralStudies.Stages.Commands.Reorder;
using Application.Features.CentralStudies.Stages.Commands.Update;
using Application.Features.CentralStudies.Stages.Queries.GetByProject;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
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

        /// <summary>تعديل تاريخ نهاية المرحلة المخطط بسبب (مرحلة غير مغلقة، لمن يدير مراحل الخطوة الحالية)</summary>
        [HttpPut("EndDate/{id}")]
        [Authorize(Policy = "EditStudyStage")]
        public async Task<ActionResult<ProjectStageDto>> ChangeEndDate(int id, [FromBody] StudyEndDateFormDto dto)
            => Ok(await _mediator.Send(new Application.Features.CentralStudies.Stages.Commands.ChangeEndDate.ChangeStudyStageEndDateCommand(id, dto)));

        /// <summary>تُغلق بعد إغلاق ما قبلها وإنجاز كل مهامها</summary>
        [HttpPut("Close/{id}")]
        [Authorize(Policy = "CloseStudyStage")]
        public async Task<ActionResult<ProjectStageDto>> Close(int id) => Ok(await _mediator.Send(new CloseStudyStageCommand(id)));

        /// <summary>يُعاد فتح آخر مرحلة مغلقة فقط (لا مراحل المستندات)</summary>
        [HttpPut("Reopen/{id}")]
        [Authorize(Policy = "CloseStudyStage")]
        public async Task<ActionResult<ProjectStageDto>> Reopen(int id) => Ok(await _mediator.Send(new ReopenStudyStageCommand(id)));
    }
}

using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Features.CentralStudies.Responses.Commands.Cancel;
using Application.Features.CentralStudies.Responses.Commands.Create;
using Application.Features.CentralStudies.Responses.Commands.Delete;
using Application.Features.CentralStudies.Responses.Commands.Submit;
using Application.Features.CentralStudies.Responses.Commands.Update;
using Application.Features.CentralStudies.Responses.Commands.UpdatePlanning;
using Application.Features.CentralStudies.Responses.Commands.UpdatePlanningOfficeDays;
using Application.Features.CentralStudies.Responses.Queries.GetById;
using Application.Features.CentralStudies.Responses.Queries.Search;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>إشعارات الرد على التكليف — يوقّعها القسم المتابع ثم التخطيط وإدارة المشاريع</summary>
    [ApiController]
    [Route("api/StudyResponses")]
    [Authorize]
    public class StudyResponsesController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyResponsesController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewStudyResponses")]
        public async Task<ActionResult<PagedResultDto<StudyResponseDto>>> GetAll([FromQuery] StudyDocumentFilterDto filter)
            => Ok(await _mediator.Send(new SearchStudyResponsesQuery(filter)));

        /// <summary>الرد مع أجزائه (المباني، بنود التكلفة وإجماليها، الكادر، الموارد) والسلسلة والتواقيع</summary>
        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewStudyResponses")]
        public async Task<ActionResult<StudyResponseDto>> Get(int id) => Ok(await _mediator.Send(new GetStudyResponseQuery(id)));

        /// <summary>لتكليف معتمد بلا رد (AssignmentId في النموذج) — الأجزاء ترسل كاملة</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyResponse")]
        public async Task<ActionResult<StudyResponseDto>> Create([FromBody] StudyResponseFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyResponseCommand(dto)));

        /// <summary>جزء القسم المتابع (مسودة أو مرفوض) — المباني والتكلفة وجدولها تُرسل كاملة وتُستبدل</summary>
        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyResponse")]
        public async Task<ActionResult<StudyResponseDto>> Update(int id, [FromBody] StudyResponseFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyResponseCommand(id, dto)));

        /// <summary>جزء التخطيط وإدارة المشاريع — بعد توقيع القسم المتابع وقبل توقيع التخطيط (الأجزاء تُرسل كاملة)</summary>
        [HttpPut("UpdatePlanning/{id}")]
        [Authorize(Policy = "EditStudyResponsePlanning")]
        public async Task<ActionResult<StudyResponseDto>> UpdatePlanning(int id, [FromBody] StudyResponsePlanningFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyResponsePlanningCommand(id, dto)));

        /// <summary>مدة إعداد الدراسة بتقدير مكتب التخطيط — نافذة جزء التخطيط نفسها، بصلاحية منفصلة</summary>
        [HttpPut("PlanningOfficeDays/{id}")]
        [Authorize(Policy = "SetStudyPlanningOfficeDuration")]
        public async Task<ActionResult<StudyResponseDto>> PlanningOfficeDays(int id, [FromBody] StudyResponsePlanningOfficeDaysFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyResponsePlanningOfficeDaysCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyResponse")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyResponseCommand(id));
            return Ok(new { message = "تم حذف إشعار الرد" });
        }

        [HttpPut("Submit/{id}")]
        [Authorize(Policy = "EditStudyResponse")]
        public async Task<ActionResult<StudyResponseDto>> Submit(int id) => Ok(await _mediator.Send(new SubmitStudyResponseCommand(id)));

        [HttpPut("Cancel/{id}")]
        [Authorize(Policy = "CancelStudyDocuments")]
        public async Task<ActionResult<StudyResponseDto>> Cancel(int id, [FromBody] StudyCancelDto dto)
            => Ok(await _mediator.Send(new CancelStudyResponseCommand(id, dto.Reason)));
    }
}

using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Features.CentralStudies.Assignments.Commands.Cancel;
using Application.Features.CentralStudies.Assignments.Commands.Create;
using Application.Features.CentralStudies.Assignments.Commands.Delete;
using Application.Features.CentralStudies.Assignments.Commands.Submit;
using Application.Features.CentralStudies.Assignments.Commands.Update;
using Application.Features.CentralStudies.Assignments.Queries.GetById;
using Application.Features.CentralStudies.Assignments.Queries.PreviewProjectCode;
using Application.Features.CentralStudies.Assignments.Queries.Search;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>التكليفات الداخلية (IPA) — يعتمدها رئيس الفرع</summary>
    [ApiController]
    [Route("api/StudyAssignments")]
    [Authorize]
    public class StudyAssignmentsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyAssignmentsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewStudyAssignments")]
        public async Task<ActionResult<PagedResultDto<StudyAssignmentDto>>> GetAll([FromQuery] StudyDocumentFilterDto filter)
            => Ok(await _mediator.Send(new SearchStudyAssignmentsQuery(filter)));

        /// <summary>التكليف مع السلسلة وسطور التوقيع</summary>
        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewStudyAssignments")]
        public async Task<ActionResult<StudyAssignmentDto>> Get(int id) => Ok(await _mediator.Send(new GetStudyAssignmentQuery(id)));

        [HttpGet("ProjectCode/{requestId}")]
        [Authorize(Policy = "AnyStudyAssignmentWrite")]
        public async Task<ActionResult> PreviewProjectCode(int requestId, [FromQuery] DateTime assignmentDate, [FromQuery] string? adminArchiveNumber,
            [FromQuery] int? assignmentId)
            => Ok(new
            {
                projectCode = await _mediator.Send(
                new PreviewStudyProjectCodeQuery(requestId, assignmentDate, adminArchiveNumber, assignmentId), HttpContext.RequestAborted)
            });

        /// <summary>لطلب معتمد بلا تكليف (RequestId في النموذج)</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyAssignment")]
        public async Task<ActionResult<StudyAssignmentDto>> Create([FromBody] StudyAssignmentFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyAssignmentCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyAssignment")]
        public async Task<ActionResult<StudyAssignmentDto>> Update(int id, [FromBody] StudyAssignmentFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyAssignmentCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyAssignment")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyAssignmentCommand(id));
            return Ok(new { message = "تم حذف التكليف" });
        }

        [HttpPut("Submit/{id}")]
        [Authorize(Policy = "EditStudyAssignment")]
        public async Task<ActionResult<StudyAssignmentDto>> Submit(int id) => Ok(await _mediator.Send(new SubmitStudyAssignmentCommand(id)));

        [HttpPut("Cancel/{id}")]
        [Authorize(Policy = "CancelStudyDocuments")]
        public async Task<ActionResult<StudyAssignmentDto>> Cancel(int id, [FromBody] StudyCancelDto dto)
            => Ok(await _mediator.Send(new CancelStudyAssignmentCommand(id, dto.Reason)));
    }
}

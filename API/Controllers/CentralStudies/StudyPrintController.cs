using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Print.Queries.GetPrint;
using Domain.Enums.CentralStudiesBranch;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>
    /// طباعة نماذج الدراسات الورقية (الطلب، التكليف، الرد، أمر البدء، CDA). صلاحية PrintStudyDocuments مع صلاحية عرض المستند،
    /// وحدّها فرع الدراسة. تعيد المستند وترويسة الطباعة والتواقيع بصور نسخها المحفوظة.
    /// </summary>
    [ApiController]
    [Route("api/StudyPrint")]
    [Authorize]
    public class StudyPrintController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyPrintController(IMediator mediator) => _mediator = mediator;

        [HttpGet("Request/{id}")]
        [Authorize(Policy = "PrintStudyDocuments")]
        public async Task<ActionResult<StudyPrintDto>> PrintRequest(int id) => Ok(await _mediator.Send(new GetStudyPrintQuery(StudyEntityType.Request, id)));

        [HttpGet("Assignment/{id}")]
        [Authorize(Policy = "PrintStudyDocuments")]
        public async Task<ActionResult<StudyPrintDto>> PrintAssignment(int id) => Ok(await _mediator.Send(new GetStudyPrintQuery(StudyEntityType.Assignment, id)));

        [HttpGet("Response/{id}")]
        [Authorize(Policy = "PrintStudyDocuments")]
        public async Task<ActionResult<StudyPrintDto>> PrintResponse(int id) => Ok(await _mediator.Send(new GetStudyPrintQuery(StudyEntityType.Response, id)));

        [HttpGet("StartOrder/{id}")]
        [Authorize(Policy = "PrintStudyDocuments")]
        public async Task<ActionResult<StudyPrintDto>> PrintStartOrder(int id) => Ok(await _mediator.Send(new GetStudyPrintQuery(StudyEntityType.StartOrder, id)));

        [HttpGet("DiwanTransaction/{id}")]
        [Authorize(Policy = "PrintStudyDocuments")]
        public async Task<ActionResult<StudyPrintDto>> PrintDiwanTransaction(int id) => Ok(await _mediator.Send(new GetStudyPrintQuery(StudyEntityType.DiwanTransaction, id)));

        [HttpGet("DesignApproval/{id}")]
        [Authorize(Policy = "PrintStudyDocuments")]
        public async Task<ActionResult<StudyPrintDto>> PrintDesignApproval(int id) => Ok(await _mediator.Send(new GetStudyPrintQuery(StudyEntityType.DesignApproval, id)));
    }
}

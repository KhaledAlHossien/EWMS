using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Features.CentralStudies.ActivityLogs.Queries.GetByRequest;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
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

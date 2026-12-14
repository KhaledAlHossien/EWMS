using Application.DTOs.Response.SystemSettings;
using Application.Features.SystemSettings.Workday.Queries.MyDay;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.SystemSettings
{
    /// <summary>«يومي»: بيانات اليوم الخاصة بالمستخدم الحالي وحده (لأي مستخدم مسجّل)</summary>
    [ApiController]
    [Route("api/Workday")]
    [Authorize]
    public class WorkdayController : ControllerBase
    {
        private readonly IMediator _mediator;

        public WorkdayController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("MyDay")]
        public async Task<ActionResult<MyDayDto>> MyDay()
            => Ok(await _mediator.Send(new GetMyDayQuery()));
    }
}

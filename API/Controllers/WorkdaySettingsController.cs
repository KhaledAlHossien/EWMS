using Application.DTOs.Request;
using Application.DTOs.Response;
using Application.Features.SystemSettings.Workday.Settings.Commands.Update;
using Application.Features.SystemSettings.Workday.Settings.Queries.Get;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    /// <summary>
    /// إعدادات الدوام ومواقيت الصلاة (صف المؤسسة الواحد). القراءة لكل مستخدم مسجّل (الواجهة تحسب منها المواقيت والفترات)،
    /// والتعديل بصلاحية EditWorkdaySettings. ViewWorkdaySettings تفتح صفحة الإعدادات في الواجهة فقط.
    /// </summary>
    [ApiController]
    [Route("api/WorkdaySettings")]
    [Authorize]
    public class WorkdaySettingsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public WorkdaySettingsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("Get")]
        public async Task<ActionResult<WorkdaySettingsResponseDto>> Get()
            => Ok(await _mediator.Send(new GetWorkdaySettingsQuery()));

        [HttpPut("Update")]
        [Authorize(Policy = "EditWorkdaySettings")]
        public async Task<ActionResult<WorkdaySettingsResponseDto>> Update([FromBody] WorkdaySettingsRequestDto dto)
            => Ok(await _mediator.Send(new UpdateWorkdaySettingsCommand(dto)));
    }
}

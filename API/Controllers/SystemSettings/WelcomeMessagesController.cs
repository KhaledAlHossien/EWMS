using Application.DTOs.Request.SystemSettings;
using Application.DTOs.Response.SystemSettings;
using Application.Features.SystemSettings.WelcomeMessages.Commands.Create;
using Application.Features.SystemSettings.WelcomeMessages.Commands.Delete;
using Application.Features.SystemSettings.WelcomeMessages.Commands.Update;
using Application.Features.SystemSettings.WelcomeMessages.Queries.GetAll;
using Application.Features.SystemSettings.WelcomeMessages.Queries.GetById;
using Application.Features.SystemSettings.WelcomeMessages.Queries.Today;
using Domain.Enums.SystemSettings;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.SystemSettings
{
    /// <summary>إعدادات النظام — الرسائل الترحيبية ورسائل الدوام: رسالة Login عشوائية مع ردّ Auth/login، ومكتبة اليوم للواجهة (Today)</summary>
    [ApiController]
    [Route("api/WelcomeMessages")]
    [Authorize]
    public class WelcomeMessagesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public WelcomeMessagesController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewWelcomeMessages")]
        public async Task<ActionResult<List<WelcomeMessageResponseDto>>> GetAll(
            [FromQuery] WorkdayPeriod? period, [FromQuery] WelcomeMessageCategory? category, [FromQuery] bool? isActive)
            => Ok(await _mediator.Send(new GetAllWelcomeMessagesQuery(period, category, isActive)));

        /// <summary>مكتبة اليوم لأي مستخدم مسجّل (بلا صلاحية خاصة): المفعّلة المطابقة لليوم والموسم، والاسم مستبدل</summary>
        [HttpGet("Today")]
        public async Task<ActionResult<List<TodayWelcomeMessageDto>>> Today()
            => Ok(await _mediator.Send(new GetTodayWelcomeMessagesQuery()));

        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewWelcomeMessages")]
        public async Task<ActionResult<WelcomeMessageResponseDto>> Get(int id)
            => Ok(await _mediator.Send(new GetWelcomeMessageByIdQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateWelcomeMessage")]
        public async Task<ActionResult<WelcomeMessageResponseDto>> Create([FromBody] WelcomeMessageRequestDto dto)
            => Ok(await _mediator.Send(new CreateWelcomeMessageCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditWelcomeMessage")]
        public async Task<ActionResult<WelcomeMessageResponseDto>> Update(int id, [FromBody] WelcomeMessageRequestDto dto)
            => Ok(await _mediator.Send(new UpdateWelcomeMessageCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteWelcomeMessage")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteWelcomeMessageCommand(id));
            return Ok(new { message = "تم حذف الرسالة الترحيبية" });
        }
    }
}

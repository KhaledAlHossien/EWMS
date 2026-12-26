using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Settings.Commands.Update;
using Application.Features.EngineeringSupervision.Settings.Queries.Get;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — الإعدادات: النسب والمدد الافتراضية التي تُنسخ إلى كل عقد جديد، ومهل التنبيه</summary>
    [ApiController]
    [Route("api/SupervisionSettings")]
    [Authorize]
    public class SupervisionSettingsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionSettingsController(IMediator mediator) => _mediator = mediator;

        /// <summary>إعدادات فرعه (branchId لمن يتصفح المؤسسة). isSaved = false: قيم افتراضية لم تُحفظ بعد</summary>
        [HttpGet("Get")]
        [Authorize(Policy = "AnySupervisionSettingsRead")]
        public async Task<ActionResult<SupervisionSettingsDto>> Get([FromQuery] int? branchId)
            => Ok(await _mediator.Send(new GetSupervisionSettingsQuery(branchId)));

        /// <summary>لا يغيّر العقود القائمة: لكل عقد نسخته من الشروط</summary>
        [HttpPut("Update")]
        [Authorize(Policy = "EditSupervisionSettings")]
        public async Task<ActionResult<SupervisionSettingsDto>> Update([FromBody] SupervisionSettingsFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionSettingsCommand(dto)));
    }
}

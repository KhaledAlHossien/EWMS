using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Penalties.Commands.Create;
using Application.Features.EngineeringSupervision.Penalties.Commands.Delete;
using Application.Features.EngineeringSupervision.Penalties.Commands.Update;
using Application.Features.EngineeringSupervision.Penalties.Queries.Calculate;
using Application.Features.EngineeringSupervision.Penalties.Queries.GetAll;
using Application.Features.EngineeringSupervision.Penalties.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — كتب غرامات التأخير: يحسبها النظام من شروط العقد، ويوقّعها قسم العقود ثم رئيس الفرع</summary>
    [ApiController]
    [Route("api/SupervisionPenalties")]
    [Authorize]
    public class SupervisionPenaltiesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionPenaltiesController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionPenalties")]
        public async Task<ActionResult<PagedResultDto<SupervisionPenaltyDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionPenaltiesQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionPenaltyDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionPenaltyByIdQuery(id)));

        /// <summary>الحساب أثناء تعبئة النموذج، بلا حفظ. 400 إن لم يكن في العقد تأخير يُغرَّم</summary>
        [HttpGet("Calculate")]
        [Authorize(Policy = "AnySupervisionPenaltyWrite")]
        public async Task<ActionResult<SupervisionPenaltyCalculationDto>> Calculate([FromQuery] int contractId, [FromQuery] int justifiedDays,
            [FromQuery] decimal? statementsTotal, [FromQuery] DateTime? delayTo)
            => Ok(await _mediator.Send(new CalculateSupervisionPenaltyQuery(contractId, delayTo, justifiedDays, statementsTotal)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionPenalty")]
        public async Task<ActionResult<SupervisionPenaltyDto>> Create([FromBody] SupervisionPenaltyFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionPenaltyCommand(dto)));

        /// <summary>المسودة أو المرفوض</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionPenalty")]
        public async Task<ActionResult<SupervisionPenaltyDto>> Update(int id, [FromBody] SupervisionPenaltyFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionPenaltyCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionPenalty")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionPenaltyCommand(id));
            return Ok(new { message = "حُذف كتاب الغرامة" });
        }
    }
}

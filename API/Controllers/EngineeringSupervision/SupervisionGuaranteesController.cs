using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Create;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Decide;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Delete;
using Application.Features.EngineeringSupervision.Guarantees.Commands.Update;
using Application.Features.EngineeringSupervision.Guarantees.Queries.GetAll;
using Application.Features.EngineeringSupervision.Guarantees.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — التأمينات والكفالات على العقود: تُضاف محجوزة، ويُقرَّر الإفراج عنها أو مصادرتها</summary>
    [ApiController]
    [Route("api/SupervisionGuarantees")]
    [Authorize]
    public class SupervisionGuaranteesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionGuaranteesController(IMediator mediator) => _mediator = mediator;

        /// <summary>contractId لتأمينات عقد، expiringWithinDays للمحجوزة التي تنتهي خلاله (والمنتهية) بترتيب انتهائها</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionGuarantees")]
        public async Task<ActionResult<PagedResultDto<SupervisionGuaranteeDto>>> GetAll([FromQuery] SupervisionGuaranteeFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionGuaranteesQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "ViewSupervisionGuarantees")]
        public async Task<ActionResult<SupervisionGuaranteeDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionGuaranteeByIdQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionGuarantee")]
        public async Task<ActionResult<SupervisionGuaranteeDto>> Create([FromBody] SupervisionGuaranteeFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionGuaranteeCommand(dto)));

        /// <summary>محجوز فقط. تغيير تاريخ الانتهاء (التمديد) يعيد التنبيه من جديد</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionGuarantee")]
        public async Task<ActionResult<SupervisionGuaranteeDto>> Update(int id, [FromBody] SupervisionGuaranteeFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionGuaranteeCommand(id, dto)));

        /// <summary>status: 2 إفراج، 3 مصادرة (بسبب)، 1 تراجع عن القرار (بسبب)</summary>
        [HttpPut("Decide/{id:int}")]
        [Authorize(Policy = "DecideSupervisionGuarantee")]
        public async Task<ActionResult<SupervisionGuaranteeDto>> Decide(int id, [FromBody] SupervisionGuaranteeDecisionFormDto dto)
            => Ok(await _mediator.Send(new DecideSupervisionGuaranteeCommand(id, dto)));

        /// <summary>محجوز بلا مرفقات فقط</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionGuarantee")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionGuaranteeCommand(id));
            return Ok(new { message = "حُذف التأمين" });
        }
    }
}

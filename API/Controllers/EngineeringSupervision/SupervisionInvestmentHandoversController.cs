using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Create;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Delete;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Commands.Update;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Queries.GetAll;
using Application.Features.EngineeringSupervision.InvestmentHandovers.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — محاضر تسليم أعمال منفذة جاهزة للاستثمار (PC_05)، بصلاحيات محاضر الاستلام. يصدّقها رئيس الفرع إلكترونياً،
    /// ويوقّعها المسلّم والمستلم على الورق.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionInvestmentHandovers")]
    [Authorize]
    public class SupervisionInvestmentHandoversController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionInvestmentHandoversController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionAcceptances")]
        public async Task<ActionResult<PagedResultDto<SupervisionInvestmentHandoverDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionInvestmentHandoversQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionInvestmentHandoverDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionInvestmentHandoverByIdQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionAcceptance")]
        public async Task<ActionResult<SupervisionInvestmentHandoverDto>> Create([FromBody] SupervisionInvestmentHandoverFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionInvestmentHandoverCommand(dto)));

        /// <summary>المسودة أو المرفوض</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionAcceptance")]
        public async Task<ActionResult<SupervisionInvestmentHandoverDto>> Update(int id, [FromBody] SupervisionInvestmentHandoverFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionInvestmentHandoverCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionAcceptance")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionInvestmentHandoverCommand(id));
            return Ok(new { message = "حُذف محضر التسليم للاستثمار" });
        }
    }
}

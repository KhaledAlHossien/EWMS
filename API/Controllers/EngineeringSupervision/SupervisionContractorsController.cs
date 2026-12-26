using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contractors.Commands.ChangeStatus;
using Application.Features.EngineeringSupervision.Contractors.Commands.Create;
using Application.Features.EngineeringSupervision.Contractors.Commands.Delete;
using Application.Features.EngineeringSupervision.Contractors.Commands.Update;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetAll;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetById;
using Application.Features.EngineeringSupervision.Contractors.Queries.GetOptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — سجل المقاولين والاستشاريين والمزوّدين، مشترك بين الأفرع كسجل المواقع</summary>
    [ApiController]
    [Route("api/SupervisionContractors")]
    [Authorize]
    public class SupervisionContractorsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionContractorsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionContractors")]
        public async Task<ActionResult<PagedResultDto<SupervisionContractorDto>>> GetAll([FromQuery] SupervisionContractorFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionContractorsQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "ViewSupervisionContractors")]
        public async Task<ActionResult<SupervisionContractorDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionContractorByIdQuery(id)));

        /// <summary>قائمة اختيار المقاول في العقد (أول 50): الاسم والأهلية بلا بياناته الشخصية. غير المؤهل يظهر بسببه ولا يُختار</summary>
        [HttpGet("Options")]
        [Authorize(Policy = "AnySupervisionContractorPick")]
        public async Task<ActionResult<List<SupervisionContractorBriefDto>>> Options([FromQuery] string? search)
            => Ok(await _mediator.Send(new GetSupervisionContractorOptionsQuery(search)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionContractor")]
        public async Task<ActionResult<SupervisionContractorDto>> Create([FromBody] SupervisionContractorFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionContractorCommand(dto)));

        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionContractor")]
        public async Task<ActionResult<SupervisionContractorDto>> Update(int id, [FromBody] SupervisionContractorFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionContractorCommand(id, dto)));

        /// <summary>إيقاف أو حرمان من التعاقد (بسبب) أو إعادة تفعيل</summary>
        [HttpPut("Status/{id:int}")]
        [Authorize(Policy = "ChangeSupervisionContractorStatus")]
        public async Task<ActionResult<SupervisionContractorDto>> Status(int id, [FromBody] SupervisionContractorStatusFormDto dto)
            => Ok(await _mediator.Send(new ChangeSupervisionContractorStatusCommand(id, dto)));

        /// <summary>من لا عقد له فقط</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionContractor")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionContractorCommand(id));
            return Ok(new { message = "حُذف المقاول" });
        }
    }
}

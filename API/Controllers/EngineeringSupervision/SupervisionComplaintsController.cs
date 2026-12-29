using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Complaints.Commands.Create;
using Application.Features.EngineeringSupervision.Complaints.Commands.Decide;
using Application.Features.EngineeringSupervision.Complaints.Commands.Delete;
using Application.Features.EngineeringSupervision.Complaints.Commands.Update;
using Application.Features.EngineeringSupervision.Complaints.Queries.GetAll;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — تظلمات العارضين في عمليات التعاقد والبت فيها. في متعدد المراحل لا يُفتح المالي وتظلم ينتظر</summary>
    [ApiController]
    [Route("api/SupervisionComplaints")]
    [Authorize]
    public class SupervisionComplaintsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionComplaintsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionTenders")]
        public async Task<ActionResult<PagedResultDto<SupervisionComplaintDto>>> GetAll([FromQuery] SupervisionComplaintFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionComplaintsQuery(filter)));

        /// <summary>من مقاول قدّم عرضاً في العملية</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "RecordSupervisionComplaint")]
        public async Task<ActionResult<SupervisionComplaintDto>> Create([FromBody] SupervisionComplaintFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionComplaintCommand(dto)));

        /// <summary>التاريخ والنص قبل البت فيه</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "RecordSupervisionComplaint")]
        public async Task<ActionResult<SupervisionComplaintDto>> Update(int id, [FromBody] SupervisionComplaintFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionComplaintCommand(id, dto)));

        /// <summary>decision: 2 مقبول، 3 مرفوض (بنص القرار وتاريخه)، 1 تراجع عن القرار (بسبب في note)</summary>
        [HttpPut("Decide/{id:int}")]
        [Authorize(Policy = "DecideSupervisionComplaint")]
        public async Task<ActionResult<SupervisionComplaintDto>> Decide(int id, [FromBody] SupervisionComplaintDecisionDto dto)
            => Ok(await _mediator.Send(new DecideSupervisionComplaintCommand(id, dto)));

        /// <summary>تظلم سُجّل خطأ ولم يُبتّ فيه</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "RecordSupervisionComplaint")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionComplaintCommand(id));
            return Ok(new { message = "حُذف التظلم" });
        }
    }
}

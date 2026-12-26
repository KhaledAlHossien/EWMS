using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Create;
using Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Delete;
using Application.Features.EngineeringSupervision.ExecutingBranches.Commands.Update;
using Application.Features.EngineeringSupervision.ExecutingBranches.Queries.GetAll;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — قائمة الأفرع التنفيذية (أسماء يختار منها المشروع، بلا حسابات)</summary>
    [ApiController]
    [Route("api/SupervisionExecutingBranches")]
    [Authorize]
    public class SupervisionExecutingBranchesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionExecutingBranchesController(IMediator mediator) => _mediator = mediator;

        /// <summary>activeOnly=true لقائمة الاختيار في نموذج المشروع</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "AnySupervisionExecutingBranchPick")]
        public async Task<ActionResult<List<SupervisionExecutingBranchDto>>> GetAll([FromQuery] int? branchId, [FromQuery] bool activeOnly = false)
            => Ok(await _mediator.Send(new GetSupervisionExecutingBranchesQuery(branchId, activeOnly)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionExecutingBranch")]
        public async Task<ActionResult<SupervisionExecutingBranchDto>> Create([FromBody] SupervisionExecutingBranchFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionExecutingBranchCommand(dto)));

        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionExecutingBranch")]
        public async Task<ActionResult<SupervisionExecutingBranchDto>> Update(int id, [FromBody] SupervisionExecutingBranchFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionExecutingBranchCommand(id, dto)));

        /// <summary>غير المستعمل فقط؛ المستعمل يُعطَّل</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionExecutingBranch")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionExecutingBranchCommand(id));
            return Ok(new { message = "حُذف الفرع التنفيذي" });
        }
    }
}

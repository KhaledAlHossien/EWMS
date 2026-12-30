using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Acceptances.Commands.Create;
using Application.Features.EngineeringSupervision.Acceptances.Commands.Delete;
using Application.Features.EngineeringSupervision.Acceptances.Commands.Update;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetAll;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetById;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetCommittees;
using Application.Features.EngineeringSupervision.Acceptances.Queries.GetProgress;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — محضرا الاستلام المؤقت (PC_01_02) والنهائي (PC_06_02)، وخطوات الاستلام في العقد. يُرسل المحضر للتوقيع من
    /// SupervisionDocuments/Submit: لجنته، ثم مخالصات الأقسام السبعة، ثم رئيس الفرع (والنهائي لجنته وحدها).
    /// </summary>
    [ApiController]
    [Route("api/SupervisionAcceptances")]
    [Authorize]
    public class SupervisionAcceptancesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionAcceptancesController(IMediator mediator) => _mediator = mediator;

        /// <summary>خطوات الاستلام في عقد: كل وثيقة وحالتها، وما يمكن بدؤه الآن</summary>
        [HttpGet("Progress/{contractId:int}")]
        [Authorize(Policy = "AnySupervisionAcceptanceProgress")]
        public async Task<ActionResult<SupervisionAcceptanceProgressDto>> Progress(int contractId)
            => Ok(await _mediator.Send(new GetSupervisionAcceptanceProgressQuery(contractId)));

        /// <summary>قرارات تشكيل لجنة المحضر في العقد (الرقم والتاريخ والحالة) لنموذجه. kind=45 أو 48</summary>
        [HttpGet("Committees/{contractId:int}")]
        [Authorize(Policy = "AnySupervisionAcceptanceWrite")]
        public async Task<ActionResult<List<SupervisionDocumentPickDto>>> Committees(int contractId, [FromQuery] int kind)
            => Ok(await _mediator.Send(new GetSupervisionAcceptanceCommitteesQuery(contractId, kind)));

        /// <summary>المؤقت والنهائي؛ kind=45 أو 48 لأحدهما</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionAcceptances")]
        public async Task<ActionResult<PagedResultDto<SupervisionAcceptanceDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionAcceptancesQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionAcceptanceDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionAcceptanceByIdQuery(id)));

        /// <summary>kind=45 لعقد انتهت أعماله، و48 لعقد استُلم مؤقتاً. لكل منهما قرار تشكيل لجنته أولاً (SupervisionDocuments، النوعان 40 و47)</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionAcceptance")]
        public async Task<ActionResult<SupervisionAcceptanceDto>> Create([FromBody] SupervisionAcceptanceFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionAcceptanceCommand(dto)));

        /// <summary>المسودة أو المرفوض</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionAcceptance")]
        public async Task<ActionResult<SupervisionAcceptanceDto>> Update(int id, [FromBody] SupervisionAcceptanceFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionAcceptanceCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionAcceptance")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionAcceptanceCommand(id));
            return Ok(new { message = "حُذف محضر الاستلام" });
        }
    }
}

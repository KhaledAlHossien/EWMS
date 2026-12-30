using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Warnings.Commands.Create;
using Application.Features.EngineeringSupervision.Warnings.Commands.Delete;
using Application.Features.EngineeringSupervision.Warnings.Commands.Update;
using Application.Features.EngineeringSupervision.Warnings.Queries.GetAll;
using Application.Features.EngineeringSupervision.Warnings.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — إنذارات المقاولين: المخالفة والمطلوب والمهلة، ويوقّعها قسم العقود ثم رئيس الفرع. الإرسال والأرشفة والإعادة
    /// والطباعة في SupervisionDocuments، وما يقترحه النظام منها في suggestedWarnings على العقد
    /// </summary>
    [ApiController]
    [Route("api/SupervisionWarnings")]
    [Authorize]
    public class SupervisionWarningsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionWarningsController(IMediator mediator) => _mediator = mediator;

        /// <summary>contractId لإنذارات عقد، وcontractorId لإنذارات مقاول في فرعي</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionWarnings")]
        public async Task<ActionResult<PagedResultDto<SupervisionWarningDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionWarningsQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionWarningDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionWarningByIdQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionWarning")]
        public async Task<ActionResult<SupervisionWarningDto>> Create([FromBody] SupervisionWarningFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionWarningCommand(dto)));

        /// <summary>المسودة أو المرفوض</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionWarning")]
        public async Task<ActionResult<SupervisionWarningDto>> Update(int id, [FromBody] SupervisionWarningFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionWarningCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionWarning")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionWarningCommand(id));
            return Ok(new { message = "حُذف الإنذار" });
        }
    }
}

using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.TenderAwards.Commands.Create;
using Application.Features.EngineeringSupervision.TenderAwards.Commands.Delete;
using Application.Features.EngineeringSupervision.TenderAwards.Commands.Update;
using Application.Features.EngineeringSupervision.TenderAwards.Queries.GetAll;
using Application.Features.EngineeringSupervision.TenderAwards.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — كتب الترسية (النوع 63) على محضر الجلسة المالية المؤرشف: توقّعها لجنتها ثم التعاقد ثم رئيس الفرع
    /// (SupervisionDocuments/Submit)، وباعتمادها تُرسى العملية.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionTenderAwards")]
    [Authorize]
    public class SupervisionTenderAwardsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionTenderAwardsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionTenders")]
        public async Task<ActionResult<PagedResultDto<SupervisionTenderAwardDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionTenderAwardsQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionTenderAwardDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionTenderAwardByIdQuery(id)));

        /// <summary>الفارغ من bidId وvalue وdurationDays: الموصى به وسعر عرضه ومدته. فائز غير الموصى به يحتاج سبباً في الملخص</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionTenderAward")]
        public async Task<ActionResult<SupervisionTenderAwardDto>> Create([FromBody] SupervisionTenderAwardFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionTenderAwardCommand(dto)));

        /// <summary>المسودة أو المرفوض</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionTenderAward")]
        public async Task<ActionResult<SupervisionTenderAwardDto>> Update(int id, [FromBody] SupervisionTenderAwardFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionTenderAwardCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionTenderAward")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionTenderAwardCommand(id));
            return Ok(new { message = "حُذف كتاب الترسية" });
        }
    }
}

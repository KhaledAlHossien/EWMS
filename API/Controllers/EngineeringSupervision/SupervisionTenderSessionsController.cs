using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.TenderSessions.Commands.Create;
using Application.Features.EngineeringSupervision.TenderSessions.Commands.Delete;
using Application.Features.EngineeringSupervision.TenderSessions.Commands.Update;
using Application.Features.EngineeringSupervision.TenderSessions.Queries.GetAll;
using Application.Features.EngineeringSupervision.TenderSessions.Queries.GetById;
using Application.Features.EngineeringSupervision.TenderSessions.Queries.GetCommittees;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — محاضر جلسات فض العروض (النوع 62): محضر لكل مرحلة، توقّعه لجنتها ومتمموها ثم التعاقد ثم رئيس الفرع
    /// (SupervisionDocuments/Submit)، وباعتماده تنتقل العملية إلى مرحلتها التالية.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionTenderSessions")]
    [Authorize]
    public class SupervisionTenderSessionsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionTenderSessionsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionTenders")]
        public async Task<ActionResult<PagedResultDto<SupervisionTenderSessionDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionTenderSessionsQuery(filter)));

        /// <summary>المحضر بأعضاء لجنته ومتمميها وجدول عروض جلسته</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionTenderSessionDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionTenderSessionByIdQuery(id)));

        /// <summary>قرارات اللجنة التي تعقد جلسة المرحلة الحالية للعملية (الرقم والتاريخ وآخر السريان والحالة) لنموذج المحضر</summary>
        [HttpGet("Committees/{tenderId:int}")]
        [Authorize(Policy = "AnySupervisionTenderSessionWrite")]
        public async Task<ActionResult<List<SupervisionDocumentPickDto>>> Committees(int tenderId)
            => Ok(await _mediator.Send(new GetSupervisionTenderSessionCommitteesQuery(tenderId)));

        /// <summary>جلسة المرحلة الحالية للعملية. committeeDocumentId فارغ = لجنة الفرع السارية يوم الجلسة</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionTenderSession")]
        public async Task<ActionResult<SupervisionTenderSessionDto>> Create([FromBody] SupervisionTenderSessionFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionTenderSessionCommand(dto)));

        /// <summary>المسودة أو المرفوض</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionTenderSession")]
        public async Task<ActionResult<SupervisionTenderSessionDto>> Update(int id, [FromBody] SupervisionTenderSessionFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionTenderSessionCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionTenderSession")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionTenderSessionCommand(id));
            return Ok(new { message = "حُذف محضر الجلسة" });
        }
    }
}

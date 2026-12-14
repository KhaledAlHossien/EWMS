using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Features.CentralStudies.StartOrders.Commands.Cancel;
using Application.Features.CentralStudies.StartOrders.Commands.Create;
using Application.Features.CentralStudies.StartOrders.Commands.Delete;
using Application.Features.CentralStudies.StartOrders.Commands.Submit;
using Application.Features.CentralStudies.StartOrders.Commands.Update;
using Application.Features.CentralStudies.StartOrders.Queries.GetById;
using Application.Features.CentralStudies.StartOrders.Queries.Search;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>أوامر بدء الدراسة (PIO) — يوقّعها رئيس القسم المختص ثم رئيس الفرع</summary>
    [ApiController]
    [Route("api/StudyStartOrders")]
    [Authorize]
    public class StudyStartOrdersController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyStartOrdersController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewStudyStartOrders")]
        public async Task<ActionResult<PagedResultDto<StudyStartOrderDto>>> GetAll([FromQuery] StudyDocumentFilterDto filter)
            => Ok(await _mediator.Send(new SearchStudyStartOrdersQuery(filter)));

        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewStudyStartOrders")]
        public async Task<ActionResult<StudyStartOrderDto>> Get(int id) => Ok(await _mediator.Send(new GetStudyStartOrderQuery(id)));

        /// <summary>من كتاب الموافقة المركزي المحال من رئيس الفرع (DiwanReplyId في النموذج)</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyStartOrder")]
        public async Task<ActionResult<StudyStartOrderDto>> Create([FromBody] StudyStartOrderFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyStartOrderCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyStartOrder")]
        public async Task<ActionResult<StudyStartOrderDto>> Update(int id, [FromBody] StudyStartOrderFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyStartOrderCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyStartOrder")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyStartOrderCommand(id));
            return Ok(new { message = "تم حذف أمر البدء" });
        }

        [HttpPut("Submit/{id}")]
        [Authorize(Policy = "EditStudyStartOrder")]
        public async Task<ActionResult<StudyStartOrderDto>> Submit(int id) => Ok(await _mediator.Send(new SubmitStudyStartOrderCommand(id)));

        [HttpPut("Cancel/{id}")]
        [Authorize(Policy = "CancelStudyDocuments")]
        public async Task<ActionResult<StudyStartOrderDto>> Cancel(int id, [FromBody] StudyCancelDto dto)
            => Ok(await _mediator.Send(new CancelStudyStartOrderCommand(id, dto.Reason)));
    }
}

using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Evaluations.Commands.Create;
using Application.Features.EngineeringSupervision.Evaluations.Commands.Delete;
using Application.Features.EngineeringSupervision.Evaluations.Commands.Update;
using Application.Features.EngineeringSupervision.Evaluations.Queries.GetAll;
using Application.Features.EngineeringSupervision.Evaluations.Queries.GetById;
using Application.Features.EngineeringSupervision.Evaluations.Queries.GetCriteria;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — بطاقات تقييم أداء المقاولين (29 بنداً من 1 إلى 5). توقيع «المشرف العام» فيها توقيع رئيس الفرع إلكترونياً،
    /// ونتائج المؤرشف منها تظهر في سجل المقاولين.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionEvaluations")]
    [Authorize]
    public class SupervisionEvaluationsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionEvaluationsController(IMediator mediator) => _mediator = mediator;

        /// <summary>محاور البطاقة وبنودها، لنموذج بطاقة جديدة</summary>
        [HttpGet("Criteria")]
        [Authorize(Policy = "AnySupervisionEvaluationCriteria")]
        public async Task<ActionResult<List<SupervisionEvaluationAxisDto>>> Criteria()
            => Ok(await _mediator.Send(new GetSupervisionEvaluationCriteriaQuery()));

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionEvaluations")]
        public async Task<ActionResult<PagedResultDto<SupervisionEvaluationDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionEvaluationsQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionEvaluationDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionEvaluationByIdQuery(id)));

        /// <summary>لعقد بدأت أعماله. العلامات قد تُستكمل لاحقاً: لا تُرسل البطاقة للتوقيع حتى تُقيَّم بنودها كلها</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionEvaluation")]
        public async Task<ActionResult<SupervisionEvaluationDto>> Create([FromBody] SupervisionEvaluationFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionEvaluationCommand(dto)));

        /// <summary>المسودة أو المرفوضة. scores العلامات كاملة، وnull = بلا تغيير</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionEvaluation")]
        public async Task<ActionResult<SupervisionEvaluationDto>> Update(int id, [FromBody] SupervisionEvaluationFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionEvaluationCommand(id, dto)));

        /// <summary>مسودة أو مرفوضة بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionEvaluation")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionEvaluationCommand(id));
            return Ok(new { message = "حُذفت بطاقة التقييم" });
        }
    }
}

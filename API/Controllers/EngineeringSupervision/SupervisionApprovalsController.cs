using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Approvals.Commands.Decide;
using Application.Features.EngineeringSupervision.Approvals.Queries.GetPending;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — التواقيع الإلكترونية: كل خطوة تنتظر ما قبلها، وتواقيع الخطوة الواحدة (أعضاء اللجنة، مخالصات الأقسام) بأي ترتيب.
    /// بآخر توقيع تُؤرشف الوثيقة ويثبت أثرها على العقد؛ وأي رفض يعيدها إلى من أعدّها.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionApprovals")]
    [Authorize]
    public class SupervisionApprovalsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionApprovalsController(IMediator mediator) => _mediator = mediator;

        /// <summary>«بانتظار توقيعي»: بمناصبي وعضويتي في اللجان، الأقدم انتظاراً أولاً</summary>
        [HttpGet("Pending")]
        [Authorize(Policy = "AnySupervisionSign")]
        public async Task<ActionResult<PagedResultDto<SupervisionPendingApprovalDto>>> Pending([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
            => Ok(await _mediator.Send(new GetPendingSupervisionApprovalsQuery(page, pageSize)));

        /// <summary>قرار على توقيع (id من signatures في تفاصيل الوثيقة أو من Pending): موافق، أو بملاحظات، أو رفض بسبب</summary>
        [HttpPut("Decide/{id:int}")]
        [Authorize(Policy = "AnySupervisionSign")]
        public async Task<ActionResult<SupervisionDocumentDto>> Decide(int id, [FromBody] SupervisionDecisionDto dto)
            => Ok(await _mediator.Send(new DecideSupervisionApprovalCommand(id, dto)));
    }
}

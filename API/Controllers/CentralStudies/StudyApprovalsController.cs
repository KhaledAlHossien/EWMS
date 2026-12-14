using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Approvals.Commands.Decide;
using Application.Features.CentralStudies.Approvals.Queries.GetByOwner;
using Application.Features.CentralStudies.Approvals.Queries.GetPending;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>
    /// التواقيع على مستندات الدراسات. ownerType: 2 تكليف، 3 رد، 4 أمر بدء، 5 مشروع (تسليم المشروع)، 10 اعتماد مخططات (CDA).
    /// </summary>
    [ApiController]
    [Route("api/StudyApprovals")]
    [Authorize]
    public class StudyApprovalsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyApprovalsController(IMediator mediator) => _mediator = mediator;

        /// <summary>بانتظار توقيعي: السطور التي أستطيع التوقيع عليها الآن (صلاحية الصفة وحدّها والترتيب)</summary>
        [HttpGet("Pending")]
        [Authorize(Policy = "AnyStudySign")]
        public async Task<ActionResult<List<StudyApprovalQueueItemDto>>> Pending()
            => Ok(await _mediator.Send(new GetPendingStudyApprovalsQuery()));

        [HttpGet("ByOwner")]
        [Authorize(Policy = "AnyStudyView")]
        public async Task<ActionResult<List<StudyApprovalDto>>> ByOwner([FromQuery] int ownerType, [FromQuery] int ownerId)
            => Ok(await _mediator.Send(new GetStudyApprovalsQuery(ownerType, ownerId)));

        /// <summary>decision: 2 معتمد، 3 معتمد مع ملاحظات، 4 مرفوض (note مطلوبة للأخيرين)</summary>
        [HttpPut("Decide/{id}")]
        [Authorize(Policy = "AnyStudySign")]
        public async Task<ActionResult<StudyApprovalDto>> Decide(int id, [FromBody] StudyDecisionDto dto)
            => Ok(await _mediator.Send(new DecideStudyApprovalCommand(id, dto)));
    }
}

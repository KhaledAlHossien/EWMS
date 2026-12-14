using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.DesignApprovals.Commands.Create;
using Application.Features.CentralStudies.DesignApprovals.Commands.Delete;
using Application.Features.CentralStudies.DesignApprovals.Commands.Update;
using Application.Features.CentralStudies.DesignApprovals.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>اعتماد المخططات الأولي (CDA) لنسخة معمارية — يوقّعه القسم المرسل ثم إدارة التصميم ثم ضبط الجودة</summary>
    [ApiController]
    [Route("api/StudyDesignApprovals")]
    [Authorize]
    public class StudyDesignApprovalsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyDesignApprovalsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewStudyDrawings")]
        public async Task<ActionResult<DesignApprovalDto>> Get(int id) => Ok(await _mediator.Send(new GetDesignApprovalQuery(id)));

        /// <summary>لنسخة قيد الإعداد: يُرقَّم CDA-yy-nnnn وتُنشأ سطور التوقيع فوراً</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateDesignApproval")]
        public async Task<ActionResult<DesignApprovalDto>> Create([FromBody] DesignApprovalFormDto dto)
            => Ok(await _mediator.Send(new CreateDesignApprovalCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditDesignApproval")]
        public async Task<ActionResult<DesignApprovalDto>> Update(int id, [FromBody] DesignApprovalFormDto dto)
            => Ok(await _mediator.Send(new UpdateDesignApprovalCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteDesignApproval")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteDesignApprovalCommand(id));
            return Ok(new { message = "تم حذف اعتماد المخططات" });
        }
    }
}

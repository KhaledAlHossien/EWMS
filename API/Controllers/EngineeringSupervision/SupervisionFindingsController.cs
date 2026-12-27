using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Findings.Queries.GetAll;
using Application.Features.EngineeringSupervision.Findings.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — الملاحظات الميدانية: قراءة فقط. تُفتح وتُتابَع وتُغلق من نتائج الزيارات (SupervisionVisits/Results)، وتبقى
    /// بمرجعها نفسه حتى تُغلق بدليل.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionFindings")]
    [Authorize(Policy = "ViewSupervisionVisits")]
    public class SupervisionFindingsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionFindingsController(IMediator mediator) => _mediator = mediator;

        /// <summary>المفتوحة أولاً بترتيب موعد معالجتها. overdue = المفتوحة التي فات موعدها</summary>
        [HttpGet("GetAll")]
        public async Task<ActionResult<PagedResultDto<SupervisionFindingDto>>> GetAll([FromQuery] SupervisionFindingFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionFindingsQuery(filter)));

        /// <summary>مع متابعاتها وصورها من كل الزيارات</summary>
        [HttpGet("Get/{id:int}")]
        public async Task<ActionResult<SupervisionFindingDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionFindingByIdQuery(id)));
    }
}

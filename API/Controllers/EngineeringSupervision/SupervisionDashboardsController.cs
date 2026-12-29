using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetContracting;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetRequestingParties;
using Application.Features.EngineeringSupervision.Dashboards.Queries.GetWaiting;
using Application.Features.EngineeringSupervision.Indicators.Queries.Get;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — لوحة رئيس قسم التعاقد (كما هي الآن) ومؤشراته (في فترة مقارنةً بسابقتها)</summary>
    [ApiController]
    [Route("api/SupervisionDashboards")]
    [Authorize]
    public class SupervisionDashboardsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionDashboardsController(IMediator mediator) => _mediator = mediator;

        /// <summary>أين العمليات والعقود، وما تعثر منها وعند من، والمواعيد القادمة، والتأمينات المحجوزة</summary>
        /// <param name="branchId">لنظرة المؤسسة؛ فارغ = كل الفروع</param>
        /// <param name="days">مدى المواعيد القادمة بالأيام (30)</param>
        [HttpGet("Contracting")]
        [Authorize(Policy = "ViewSupervisionContractingDashboard")]
        public async Task<ActionResult<SupervisionContractingDashboardDto>> Contracting([FromQuery] int? branchId, [FromQuery] int? days)
            => Ok(await _mediator.Send(new GetSupervisionContractingDashboardQuery(branchId, days)));

        /// <summary>كل ما ينتظر خطوة، الأقدم أولاً، بأسماء من ينتظرهم</summary>
        [HttpGet("Waiting")]
        [Authorize(Policy = "ViewSupervisionContractingDashboard")]
        public async Task<ActionResult<PagedResultDto<SupervisionWaitingDto>>> Waiting([FromQuery] SupervisionWaitingFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionWaitingQuery(filter)));

        [HttpGet("Indicators")]
        [Authorize(Policy = "ViewSupervisionIndicators")]
        public async Task<ActionResult<SupervisionIndicatorsDto>> Indicators([FromQuery] SupervisionIndicatorFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionIndicatorsQuery(filter)));

        /// <summary>خيارات فلتر «الجهة الطالبة» في المؤشرات</summary>
        [HttpGet("RequestingParties")]
        [Authorize(Policy = "ViewSupervisionIndicators")]
        public async Task<ActionResult<List<string>>> RequestingParties([FromQuery] int? branchId)
            => Ok(await _mediator.Send(new GetSupervisionRequestingPartiesQuery(branchId)));
    }
}

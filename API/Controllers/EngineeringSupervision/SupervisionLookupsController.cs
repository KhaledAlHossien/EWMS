using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Lookups.Queries.GetEmployees;
using Application.Features.EngineeringSupervision.Lookups.Queries.GetEnums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — قيم القوائم الثابتة بأسمائها العربية، وموظفو الفرع لاختيار متابع المشروع</summary>
    [ApiController]
    [Route("api/SupervisionLookups")]
    [Authorize]
    public class SupervisionLookupsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionLookupsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("Enums")]
        [Authorize(Policy = "AnySupervisionView")]
        public async Task<ActionResult<Dictionary<string, List<SupervisionEnumValueDto>>>> Enums()
            => Ok(await _mediator.Send(new GetSupervisionEnumsQuery()));

        /// <summary>موظفو فرع المستخدم؛ ومن يتصفح المؤسسة يمرر branchId</summary>
        [HttpGet("Employees")]
        [Authorize(Policy = "AnySupervisionEmployeePick")]
        public async Task<ActionResult<List<SupervisionEmployeeDto>>> Employees([FromQuery] int? branchId = null)
            => Ok(await _mediator.Send(new GetSupervisionEmployeesQuery(branchId)));
    }
}

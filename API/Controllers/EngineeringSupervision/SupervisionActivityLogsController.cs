using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByContractor;
using Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByDocument;
using Application.Features.EngineeringSupervision.ActivityLogs.Queries.GetByProject;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>فرع الإشراف — سجل النشاط: من فعل ماذا ومتى، الأحدث أولاً (100 سطر في الصفحة على الأكثر)</summary>
    [ApiController]
    [Route("api/SupervisionActivityLogs")]
    [Authorize(Policy = "ViewSupervisionActivityLog")]
    public class SupervisionActivityLogsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionActivityLogsController(IMediator mediator) => _mediator = mediator;

        /// <summary>المشروع وعقوده وكفالاته وجداول كمياته ومرفقاته</summary>
        [HttpGet("ByProject/{projectId:int}")]
        public async Task<ActionResult<PagedResultDto<SupervisionActivityLogDto>>> ByProject(int projectId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
            => Ok(await _mediator.Send(new GetSupervisionProjectLogQuery(projectId, page, pageSize)));

        /// <summary>وثيقة وحدها، ومنها تواقيع ما قبل إعادة إرسالها. يحتاج أيضاً أن يحق له عرض الوثيقة</summary>
        [HttpGet("ByDocument/{documentId:int}")]
        public async Task<ActionResult<PagedResultDto<SupervisionActivityLogDto>>> ByDocument(int documentId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
            => Ok(await _mediator.Send(new GetSupervisionDocumentLogQuery(documentId, page, pageSize)));

        /// <summary>يحتاج أيضاً صلاحية عرض المقاولين</summary>
        [HttpGet("ByContractor/{contractorId:int}")]
        public async Task<ActionResult<PagedResultDto<SupervisionActivityLogDto>>> ByContractor(int contractorId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
            => Ok(await _mediator.Send(new GetSupervisionContractorLogQuery(contractorId, page, pageSize)));
    }
}

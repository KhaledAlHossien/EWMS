using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.QualityReports.Commands.Create;
using Application.Features.EngineeringSupervision.QualityReports.Commands.Delete;
using Application.Features.EngineeringSupervision.QualityReports.Commands.Update;
using Application.Features.EngineeringSupervision.QualityReports.Queries.GetAll;
using Application.Features.EngineeringSupervision.QualityReports.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — تقارير لجنة الجودة عند الاستلام (PC_02_02). إرسالها للتوقيع من SupervisionDocuments/Submit، وتواقيعها من
    /// SupervisionApprovals.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionQualityReports")]
    [Authorize]
    public class SupervisionQualityReportsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionQualityReportsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionQualityReports")]
        public async Task<ActionResult<PagedResultDto<SupervisionQualityReportDto>>> GetAll([FromQuery] SupervisionDocumentFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionQualityReportsQuery(filter)));

        /// <summary>التقرير بفحوصه وملاحظاته ومتابعاته، وملاحظات العقد التي لم يتابعها (للمسودة). ويراه من ينتظر توقيعه</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionDocumentRead")]
        public async Task<ActionResult<SupervisionQualityReportDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionQualityReportByIdQuery(id)));

        /// <summary>لعقد انتهت أعماله. ملاحظاته تُفتح على العقد فوراً، وتُغلق بعدها بزيارة أو تقرير بدليل</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionQualityReport")]
        public async Task<ActionResult<SupervisionQualityReportDto>> Create([FromBody] SupervisionQualityReportFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionQualityReportCommand(dto)));

        /// <summary>المسودة أو المرفوض. كل قائمة كاملة، وnull = بلا تغيير</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionQualityReport")]
        public async Task<ActionResult<SupervisionQualityReportDto>> Update(int id, [FromBody] SupervisionQualityReportFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionQualityReportCommand(id, dto)));

        /// <summary>مسودة أو مرفوض بلا مرفقات؛ وتُحذف ملاحظاته ما لم تتابعها زيارة</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionQualityReport")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionQualityReportCommand(id));
            return Ok(new { message = "حُذف تقرير لجنة الجودة" });
        }
    }
}

using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Visits.Commands.Cancel;
using Application.Features.EngineeringSupervision.Visits.Commands.Create;
using Application.Features.EngineeringSupervision.Visits.Commands.Delete;
using Application.Features.EngineeringSupervision.Visits.Commands.SaveResults;
using Application.Features.EngineeringSupervision.Visits.Commands.Update;
using Application.Features.EngineeringSupervision.Visits.Queries.GetAll;
using Application.Features.EngineeringSupervision.Visits.Queries.GetById;
using Application.Features.EngineeringSupervision.Visits.Queries.GetSheet;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — الزيارات الميدانية (P_03). تُسجَّل قبل الخروج ← تُطبع ورقتها (Sheet) ← تُدخل نتائجها بعد العودة (Results) ←
    /// ترفع صورتها الموقّعة وتُؤرشف (SupervisionDocuments/Archive). من اسمه على الزيارة وله إدخال نتائج زياراته يراها ويُدخل
    /// نتائجها بلا صلاحيات الزيارات العامة.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionVisits")]
    [Authorize]
    public class SupervisionVisitsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionVisitsController(IMediator mediator) => _mediator = mediator;

        /// <summary>state: 1 مخططة، 2 تنتظر النتائج، 3 تنتظر الأرشفة، 4 مؤرشفة، 5 ملغاة. mine = زياراتي</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "AnySupervisionVisitView")]
        public async Task<ActionResult<PagedResultDto<SupervisionVisitDto>>> GetAll([FromQuery] SupervisionVisitFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionVisitsQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "AnySupervisionVisitView")]
        public async Task<ActionResult<SupervisionVisitDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionVisitByIdQuery(id)));

        /// <summary>ما يُطبع قبل الخروج: بيانات المشروع والعقد، والملاحظات المفتوحة بمراجعها</summary>
        [HttpGet("Sheet/{id:int}")]
        [Authorize(Policy = "AnySupervisionVisitView")]
        public async Task<ActionResult<SupervisionVisitSheetDto>> Sheet(int id)
            => Ok(await _mediator.Send(new GetSupervisionVisitSheetQuery(id)));

        /// <summary>plannedAt بالوقت المحلي (2026-12-28T09:30)، ويُقبل ماضياً لزيارة تمت</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionVisit")]
        public async Task<ActionResult<SupervisionVisitDto>> Create([FromBody] SupervisionVisitFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionVisitCommand(dto)));

        /// <summary>النوع والموعد ومن يخرج؛ العقد لا يتغير</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionVisit")]
        public async Task<ActionResult<SupervisionVisitDto>> Update(int id, [FromBody] SupervisionVisitFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionVisitCommand(id, dto)));

        /// <summary>النتائج بعد العودة، وتُعدَّل حتى الأرشفة. findings وchecks وfollowUps كل قائمة كاملة، وnull = بلا تغيير</summary>
        [HttpPut("Results/{id:int}")]
        [Authorize(Policy = "AnySupervisionVisitResults")]
        public async Task<ActionResult<SupervisionVisitDto>> Results(int id, [FromBody] SupervisionVisitResultsDto dto)
            => Ok(await _mediator.Send(new SaveSupervisionVisitResultsCommand(id, dto)));

        /// <summary>زيارة لم تتم، بسبب؛ وتعود مخططة بـ SupervisionDocuments/ReturnToDraft</summary>
        [HttpPut("Cancel/{id:int}")]
        [Authorize(Policy = "EditSupervisionVisit")]
        public async Task<ActionResult<SupervisionVisitDto>> Cancel(int id, [FromBody] SupervisionReasonDto dto)
            => Ok(await _mediator.Send(new CancelSupervisionVisitCommand(id, dto)));

        /// <summary>سُجّلت خطأً: مسودة بلا مرفقات، ولم تتابع زيارة أخرى ملاحظاتها</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionVisit")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionVisitCommand(id));
            return Ok(new { message = "حُذفت الزيارة" });
        }
    }
}

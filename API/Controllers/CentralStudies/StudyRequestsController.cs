using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Features.CentralStudies.Requests.Commands.Cancel;
using Application.Features.CentralStudies.Requests.Commands.Create;
using Application.Features.CentralStudies.Requests.Commands.Delete;
using Application.Features.CentralStudies.Requests.Commands.SetOfficialNumber;
using Application.Features.CentralStudies.Requests.Commands.Submit;
using Application.Features.CentralStudies.Requests.Commands.Update;
using Application.Features.CentralStudies.Requests.Queries.GetById;
using Application.Features.CentralStudies.Requests.Queries.Search;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    // سلسلة ما قبل المشروع: الطلب ← التكليف (IPA) ← الرد ← أمر البدء (PIO). كل مستند:
    // GetAll (بحث مقسّم صفحات) / Get / Create / Update / Delete (المسودة فقط) / Submit (إرسال للاعتماد) / Cancel (مع السبب).
    // حدّ كل الصلاحيات: مستندات فرعه (والمؤسسة كلها لنظرة المؤسسة) — يطبّقه الـ handler.

    /// <summary>طلبات تجهيز الدراسة — Submit يسجّل الطلب نهائياً (معتمد مباشرة، بلا تواقيع)</summary>
    [ApiController]
    [Route("api/StudyRequests")]
    [Authorize]
    public class StudyRequestsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyRequestsController(IMediator mediator) => _mediator = mediator;

        /// <summary>بحث: status، search (الرقم أو الجهة)، branchId (لنظرة المؤسسة)، from، to، page، pageSize</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewStudyRequests")]
        public async Task<ActionResult<PagedResultDto<StudyRequestDto>>> GetAll([FromQuery] StudyDocumentFilterDto filter)
            => Ok(await _mediator.Send(new SearchStudyRequestsQuery(filter)));

        /// <summary>الطلب مع سلسلة الدراسة (Chain) وأعلام الإجراءات</summary>
        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewStudyRequests")]
        public async Task<ActionResult<StudyRequestDto>> Get(int id) => Ok(await _mediator.Send(new GetStudyRequestQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyRequest")]
        public async Task<ActionResult<StudyRequestDto>> Create([FromBody] StudyRequestFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyRequestCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyRequest")]
        public async Task<ActionResult<StudyRequestDto>> Update(int id, [FromBody] StudyRequestFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyRequestCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyRequest")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyRequestCommand(id));
            return Ok(new { message = "تم حذف الطلب" });
        }

        [HttpPut("Submit/{id}")]
        [Authorize(Policy = "EditStudyRequest")]
        public async Task<ActionResult<StudyRequestDto>> Submit(int id) => Ok(await _mediator.Send(new SubmitStudyRequestCommand(id)));

        /// <summary>الرقم الرسمي لطلب شفهي وصل كتابه: يحل محل XXX في الطلب وفي كود المشروع، في أي مرحلة ما لم يُلغَ الطلب</summary>
        [HttpPut("OfficialNumber/{id}")]
        [Authorize(Policy = "EditStudyRequest")]
        public async Task<ActionResult<StudyRequestDto>> OfficialNumber(int id, [FromBody] StudyRequestOfficialNumberDto dto)
            => Ok(await _mediator.Send(new SetStudyRequestOfficialNumberCommand(id, dto)));

        [HttpPut("Cancel/{id}")]
        [Authorize(Policy = "CancelStudyDocuments")]
        public async Task<ActionResult<StudyRequestDto>> Cancel(int id, [FromBody] StudyCancelDto dto)
            => Ok(await _mediator.Send(new CancelStudyRequestCommand(id, dto.Reason)));
    }
}

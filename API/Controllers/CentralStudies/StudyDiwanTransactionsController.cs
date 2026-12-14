using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Features.CentralStudies.DiwanTransactions.Commands.Cancel;
using Application.Features.CentralStudies.DiwanTransactions.Commands.Create;
using Application.Features.CentralStudies.DiwanTransactions.Commands.Delete;
using Application.Features.CentralStudies.DiwanTransactions.Commands.Refer;
using Application.Features.CentralStudies.DiwanTransactions.Commands.RequestRevision;
using Application.Features.CentralStudies.DiwanTransactions.Commands.Return;
using Application.Features.CentralStudies.DiwanTransactions.Commands.Submit;
using Application.Features.CentralStudies.DiwanTransactions.Commands.Update;
using Application.Features.CentralStudies.DiwanTransactions.Queries.GetById;
using Application.Features.CentralStudies.DiwanTransactions.Queries.Search;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>
    /// معاملات الديوان (DWN) — بين الرد المعتمد وأمر البدء: Create يسجّل الصادر لرد معتمد (responseId في النموذج)، Update يكمل الرد
    /// المركزي، وصورة الكتاب مرفق عادي (StudyAttachments، ownerType = 14)، ثم Submit لاعتماد رئيس الفرع (StudyApprovals).
    /// </summary>
    [ApiController]
    [Route("api/StudyDiwanTransactions")]
    [Authorize]
    public class StudyDiwanTransactionsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public StudyDiwanTransactionsController(IMediator mediator) => _mediator = mediator;

        /// <summary>بحث: status، search (رقم المعاملة أو الصادر أو الرد المركزي أو إشعار الرد أو الكود أو الجهة)، branchId، from/to، page، pageSize</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewStudyDiwanTransactions")]
        public async Task<ActionResult<PagedResultDto<StudyDiwanTransactionDto>>> GetAll([FromQuery] StudyDocumentFilterDto filter)
            => Ok(await _mediator.Send(new SearchStudyDiwanTransactionsQuery(filter)));

        /// <summary>المعاملة مع السلسلة وسطر توقيع رئيس الفرع</summary>
        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewStudyDiwanTransactions")]
        public async Task<ActionResult<StudyDiwanTransactionDto>> Get(int id) => Ok(await _mediator.Send(new GetStudyDiwanTransactionQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyDiwanTransaction")]
        public async Task<ActionResult<StudyDiwanTransactionDto>> Create([FromBody] StudyDiwanTransactionFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyDiwanTransactionCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyDiwanTransaction")]
        public async Task<ActionResult<StudyDiwanTransactionDto>> Update(int id, [FromBody] StudyDiwanTransactionFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyDiwanTransactionCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyDiwanTransaction")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyDiwanTransactionCommand(id));
            return Ok(new { message = "تم حذف معاملة الديوان" });
        }

        [HttpPut("Submit/{id}")]
        [Authorize(Policy = "EditStudyDiwanTransaction")]
        public async Task<ActionResult<StudyDiwanTransactionDto>> Submit(int id) => Ok(await _mediator.Send(new SubmitStudyDiwanTransactionCommand(id)));

        /// <summary>رئيس الفرع: إحالة إلى مدير المشاريع بقرار الديوان المركزي { centralDecision: 1 موافقة | 2 رفض, note (إلزامية للرفض), rowVersion }</summary>
        [HttpPut("Refer/{id}")]
        [Authorize(Policy = "SignStudyAsBranchHead")]
        public async Task<ActionResult<StudyDiwanTransactionDto>> Refer(int id, [FromBody] StudyDiwanReferFormDto dto)
            => Ok(await _mediator.Send(new ReferStudyDiwanTransactionCommand(id, dto)));

        /// <summary>رئيس الفرع: إعادة إلى الديوان لتصحيح المعاملة أو مرفقاتها { reason, rowVersion }</summary>
        [HttpPut("Return/{id}")]
        [Authorize(Policy = "SignStudyAsBranchHead")]
        public async Task<ActionResult<StudyDiwanTransactionDto>> Return(int id, [FromBody] StudyDiwanReturnFormDto dto)
            => Ok(await _mediator.Send(new ReturnStudyDiwanTransactionCommand(id, dto)));

        /// <summary>مدير المشاريع بعد الرفض المركزي: { kind: 1 تعديل تخطيطي | 2 تعديل فني, reason, rowVersion }</summary>
        [HttpPut("RequestRevision/{id}")]
        [Authorize(Policy = "HandleStudyDiwanRejection")]
        public async Task<ActionResult<StudyDiwanTransactionDto>> RequestRevision(int id, [FromBody] StudyDiwanRevisionFormDto dto)
            => Ok(await _mediator.Send(new RequestStudyDiwanRevisionCommand(id, dto)));

        [HttpPut("Cancel/{id}")]
        [Authorize(Policy = "CancelStudyDocuments")]
        public async Task<ActionResult<StudyDiwanTransactionDto>> Cancel(int id, [FromBody] StudyCancelDto dto)
            => Ok(await _mediator.Send(new CancelStudyDiwanTransactionCommand(id, dto.Reason)));
    }
}

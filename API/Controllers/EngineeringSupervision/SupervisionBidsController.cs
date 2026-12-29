using API.Uploads;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Bids.Commands.Create;
using Application.Features.EngineeringSupervision.Bids.Commands.Delete;
using Application.Features.EngineeringSupervision.Bids.Commands.EnterPrice;
using Application.Features.EngineeringSupervision.Bids.Commands.Evaluate;
using Application.Features.EngineeringSupervision.Bids.Commands.ImportPrices;
using Application.Features.EngineeringSupervision.Bids.Commands.Update;
using Application.Features.EngineeringSupervision.Bids.Commands.Withdraw;
using Application.Features.EngineeringSupervision.Bids.Queries.GetById;
using Domain.Enums.EngineeringSupervision;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — عروض المقاولين في عمليات التعاقد: سجل الاستلام، ثم علامات مغلفاتها وأسعارها. النتيجة والرتبة يحسبهما الخادم.
    /// قائمتها في تفاصيل عمليتها، وتأميناتها الأولية في SupervisionGuarantees (bidId).
    /// </summary>
    [ApiController]
    [Route("api/SupervisionBids")]
    [Authorize]
    public class SupervisionBidsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionBidsController(IMediator mediator) => _mediator = mediator;

        /// <summary>العرض بعلامات معاييره وبطاقة متطلبات المقاول وأسعار بنوده</summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "ViewSupervisionTenders")]
        public async Task<ActionResult<SupervisionBidDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionBidByIdQuery(id)));

        /// <summary>سطر في سجل الاستلام ما دام مفتوحاً؛ عرض واحد لكل مقاول. receivedAt فارغ = الآن</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "ReceiveSupervisionBid")]
        public async Task<ActionResult<SupervisionBidDto>> Create([FromBody] SupervisionBidFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionBidCommand(dto)));

        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "ReceiveSupervisionBid")]
        public async Task<ActionResult<SupervisionBidDto>> Update(int id, [FromBody] SupervisionBidFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionBidCommand(id, dto)));

        /// <summary>سطر سُجّل خطأ، بلا تأمين ولا مرفقات؛ ومن تراجع يُسجَّل انسحابه</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "ReceiveSupervisionBid")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionBidCommand(id));
            return Ok(new { message = "حُذف العرض من سجل الاستلام" });
        }

        /// <summary>withdraw=true تسجيل انسحاب بسبب قبل الترسية، وfalse التراجع عنه</summary>
        [HttpPut("Withdraw/{id:int}")]
        [Authorize(Policy = "ReceiveSupervisionBid")]
        public async Task<ActionResult<SupervisionBidDto>> Withdraw(int id, [FromBody] SupervisionBidWithdrawDto dto)
            => Ok(await _mediator.Send(new WithdrawSupervisionBidCommand(id, dto)));

        /// <summary>علامات مغلف الوثائق وبطاقة المتطلبات. exclusionReason سبب تكتبه اللجنة؛ وعدم بلوغ الحد يُستبعد وحده</summary>
        [HttpPut("EvaluateDocuments/{id:int}")]
        [Authorize(Policy = "EvaluateSupervisionBid")]
        public async Task<ActionResult<SupervisionBidDto>> EvaluateDocuments(int id, [FromBody] SupervisionBidEvaluationDto dto)
            => Ok(await _mediator.Send(new EvaluateSupervisionBidCommand(id, SupervisionTenderPhase.Documents, dto)));

        /// <summary>علامات المغلف الفني لعرض مؤهل، في متعدد المراحل</summary>
        [HttpPut("EvaluateTechnical/{id:int}")]
        [Authorize(Policy = "EvaluateSupervisionBid")]
        public async Task<ActionResult<SupervisionBidDto>> EvaluateTechnical(int id, [FromBody] SupervisionBidEvaluationDto dto)
            => Ok(await _mediator.Send(new EvaluateSupervisionBidCommand(id, SupervisionTenderPhase.Technical, dto)));

        /// <summary>السعر والمدة لعرض وصل إلى المالي. price فارغ مع أسعار البنود = مجموعها؛ وكلاهما فارغ يمسح السعر</summary>
        [HttpPut("Price/{id:int}")]
        [Authorize(Policy = "EnterSupervisionBidPrices")]
        public async Task<ActionResult<SupervisionBidDto>> Price(int id, [FromBody] SupervisionBidPriceFormDto dto)
            => Ok(await _mediator.Send(new EnterSupervisionBidPriceCommand(id, dto)));

        /// <summary>
        /// ملف ‎.xlsx (حقل file) من SupervisionTenders/ExportItems بعد ملء أسعاره. dryRun=true معاينة بلا حفظ؛ false يحفظ الملف كاملاً أو يرفضه (400).
        /// </summary>
        [HttpPost("ImportPrices/{id:int}")]
        [Authorize(Policy = "EnterSupervisionBidPrices")]
        [RequestSizeLimit(ExcelUpload.MaxRequestBytes)]
        public async Task<ActionResult<SupervisionItemsImportReportDto>> ImportPrices(int id, IFormFile? file, [FromQuery] bool dryRun = true)
            => Ok(await _mediator.Send(new ImportSupervisionBidPricesCommand(id, await ExcelUpload.ReadAsync(file), dryRun)));
    }
}

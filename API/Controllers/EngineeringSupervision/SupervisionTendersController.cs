using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Tenders.Commands.Announce;
using Application.Features.EngineeringSupervision.Tenders.Commands.Approve;
using Application.Features.EngineeringSupervision.Tenders.Commands.Cancel;
using Application.Features.EngineeringSupervision.Tenders.Commands.Create;
using Application.Features.EngineeringSupervision.Tenders.Commands.CreateContract;
using Application.Features.EngineeringSupervision.Tenders.Commands.Delete;
using Application.Features.EngineeringSupervision.Tenders.Commands.Extend;
using Application.Features.EngineeringSupervision.Tenders.Commands.Fail;
using Application.Features.EngineeringSupervision.Tenders.Commands.OpenFinancial;
using Application.Features.EngineeringSupervision.Tenders.Commands.Retender;
using Application.Features.EngineeringSupervision.Tenders.Commands.ReturnToDraft;
using Application.Features.EngineeringSupervision.Tenders.Commands.SetSecretValue;
using Application.Features.EngineeringSupervision.Tenders.Commands.StartOpening;
using Application.Features.EngineeringSupervision.Tenders.Commands.Update;
using Application.Features.EngineeringSupervision.Tenders.Commands.WinnerWithdrew;
using Application.Features.EngineeringSupervision.Tenders.Queries.ExportItems;
using Application.Features.EngineeringSupervision.Tenders.Queries.GetAll;
using Application.Features.EngineeringSupervision.Tenders.Queries.GetById;
using Application.Features.EngineeringSupervision.Tenders.Queries.GetDefaults;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — عمليات التعاقد: طلب، فاعتماد، فإعلان واستلام عروض، ففتح وتقييم، فترسية وعقد. المسار يحدد مراحلها: مباشر (المالي وحده)،
    /// أو مناقصة وعروض أسعار (الوثائق ثم المالي)، أو متعدد المراحل (الوثائق ثم الفني ثم المالي). العروض في SupervisionBids، ومحاضر الجلسات في
    /// SupervisionTenderSessions، وكتاب الترسية في SupervisionTenderAwards، والتظلمات في SupervisionComplaints، وقرارا لجنتي الفض (60 و61)
    /// وإخطار الترسية (64) في SupervisionDocuments. كل خطوة ترجع العملية كاملة بأعلامها.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionTenders")]
    [Authorize]
    public class SupervisionTendersController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SupervisionTendersController(IMediator mediator) => _mediator = mediator;

        /// <summary>عمليات فرعي (الأحدث أولاً) بلا بنودها وعروضها</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionTenders")]
        public async Task<ActionResult<PagedResultDto<SupervisionTenderDto>>> GetAll([FromQuery] SupervisionTenderFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionTendersQuery(filter)));

        /// <summary>
        /// العملية بمعاييرها وبنودها وعروضها (مرتّبة بعد المالي) ووثائقها وتنبيهاتها. الكلفة التقديرية بصلاحية ViewSupervisionEstimatedPrices،
        /// والسعر السري بصلاحيته وحده.
        /// </summary>
        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "ViewSupervisionTenders")]
        public async Task<ActionResult<SupervisionTenderDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionTenderByIdQuery(id)));

        /// <summary>ما يُملأ به نموذج طلب جديد لمسار: حدود الفرع وشروطه ومعايير بطاقاته، ومعايير اختيارية يضيفها من شاء</summary>
        [HttpGet("Defaults")]
        [Authorize(Policy = "AnySupervisionTenderWrite")]
        public async Task<ActionResult<SupervisionTenderDefaultsDto>> Defaults([FromQuery] int projectId, [FromQuery] int path)
            => Ok(await _mediator.Send(new GetSupervisionTenderDefaultsQuery(projectId, path)));

        /// <summary>البنود المطروحة في Excel بعمود سعر فارغ: يملؤه العارض، ثم يُستورد إلى عرضه (SupervisionBids/ImportPrices)</summary>
        [HttpGet("ExportItems/{id:int}")]
        [Authorize(Policy = "ViewSupervisionTenders")]
        public async Task<IActionResult> ExportItems(int id)
        {
            var file = await _mediator.Send(new ExportSupervisionTenderItemsQuery(id));
            return File(file.Content, file.ContentType, file.FileName);
        }

        /// <summary>مسودة طلب لمشروع مفتوح. الحدود والشروط والمعايير الفارغة (null) تُؤخذ من إعدادات الفرع</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> Create([FromBody] SupervisionTenderFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionTenderCommand(dto)));

        /// <summary>المسودة فقط؛ والمشروع لا يتغير. items أو criteria بقيمة null = بلا تغيير</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> Update(int id, [FromBody] SupervisionTenderFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionTenderCommand(id, dto)));

        /// <summary>مسودة بلا مرفقات</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionTender")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionTenderCommand(id));
            return Ok(new { message = "حُذف طلب التعاقد" });
        }

        /// <summary>مسودة مكتملة تُعتمد للإعلان (ما ينقصها في approvalProblem)</summary>
        [HttpPut("Approve/{id:int}")]
        [Authorize(Policy = "ApproveSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> Approve(int id, [FromBody] SupervisionStepDto dto)
            => Ok(await _mediator.Send(new ApproveSupervisionTenderCommand(id, dto)));

        /// <summary>معتمد لم يُعلن بعد يعود مسودة لتصحيحه، بسبب</summary>
        [HttpPut("ReturnToDraft/{id:int}")]
        [Authorize(Policy = "ApproveSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> ReturnToDraft(int id, [FromBody] SupervisionReasonDto dto)
            => Ok(await _mediator.Send(new ReturnSupervisionTenderCommand(id, dto)));

        /// <summary>الإعلان أو طلب عروض الأسعار: يبدأ استلام العروض. مدة أقصر من حد الفرع تحتاج قراراً معللاً (عدا المباشر)</summary>
        [HttpPut("Announce/{id:int}")]
        [Authorize(Policy = "AnnounceSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> Announce(int id, [FromBody] SupervisionTenderAnnounceDto dto)
            => Ok(await _mediator.Send(new AnnounceSupervisionTenderCommand(id, dto)));

        /// <summary>تمديد التقديم ما لم يبدأ الفتح</summary>
        [HttpPut("Extend/{id:int}")]
        [Authorize(Policy = "AnnounceSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> Extend(int id, [FromBody] SupervisionTenderExtendDto dto)
            => Ok(await _mediator.Send(new ExtendSupervisionTenderCommand(id, dto)));

        /// <summary>انتهى التقديم وتُفتح المغلفات: تُقفل العروض، ويبدأ تقييم الوثائق (أو المالي في المباشر)</summary>
        [HttpPut("StartOpening/{id:int}")]
        [Authorize(Policy = "EvaluateSupervisionBid")]
        public async Task<ActionResult<SupervisionTenderDto>> StartOpening(int id, [FromBody] SupervisionStepDto dto)
            => Ok(await _mediator.Send(new StartSupervisionTenderOpeningCommand(id, dto)));

        /// <summary>متعدد المراحل: انتهت مهلة الاعتراض على النتيجة الفنية ولا تظلم ينتظر البت</summary>
        [HttpPut("OpenFinancial/{id:int}")]
        [Authorize(Policy = "EvaluateSupervisionBid")]
        public async Task<ActionResult<SupervisionTenderDto>> OpenFinancial(int id, [FromBody] SupervisionStepDto dto)
            => Ok(await _mediator.Send(new OpenSupervisionTenderFinancialCommand(id, dto)));

        /// <summary>السعر السري قبل إدخال أول سعر؛ value = null يمسحه</summary>
        [HttpPut("SecretValue/{id:int}")]
        [Authorize(Policy = "SetSupervisionTenderSecretValue")]
        public async Task<ActionResult<SupervisionTenderDto>> SecretValue(int id, [FromBody] SupervisionTenderSecretValueDto dto)
            => Ok(await _mediator.Send(new SetSupervisionTenderSecretValueCommand(id, dto)));

        /// <summary>إعلان الفشل بعد الإعلان وقبل الترسية، بسبب، ونهائي (يُعاد طرحها بعملية جديدة)</summary>
        [HttpPut("Fail/{id:int}")]
        [Authorize(Policy = "CloseSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> Fail(int id, [FromBody] SupervisionTenderCloseDto dto)
            => Ok(await _mediator.Send(new FailSupervisionTenderCommand(id, dto)));

        /// <summary>إلغاء عملية لا عقد قائم منها، بسبب، ونهائي</summary>
        [HttpPut("Cancel/{id:int}")]
        [Authorize(Policy = "CloseSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> Cancel(int id, [FromBody] SupervisionTenderCloseDto dto)
            => Ok(await _mediator.Send(new CancelSupervisionTenderCommand(id, dto)));

        /// <summary>اعتذر الفائز أو فاتته مهلة التعاقد: يُستبعد، وتعود العملية إلى ما قبل الترسية</summary>
        [HttpPut("WinnerWithdrew/{id:int}")]
        [Authorize(Policy = "CloseSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> WinnerWithdrew(int id, [FromBody] SupervisionReasonDto dto)
            => Ok(await _mediator.Send(new RecordSupervisionTenderWinnerWithdrawalCommand(id, dto)));

        /// <summary>عملية فشلت أو أُلغيت تُعاد مسودةً جديدة بالبيانات نفسها، مرة واحدة. ترجع العملية الجديدة</summary>
        [HttpPost("Retender/{id:int}")]
        [Authorize(Policy = "CreateSupervisionTender")]
        public async Task<ActionResult<SupervisionTenderDto>> Retender(int id, [FromBody] SupervisionStepDto dto)
            => Ok(await _mediator.Send(new RetenderSupervisionTenderCommand(id, dto)));

        /// <summary>
        /// عقد قيد الإعداد من الترسية: مقاولها وقيمتها ومدتها وشروط الطلب ونطاقه وبنوده بأسعار الفائز، ومعه سعر الصرف إن كان بالدولار
        /// (اختياري). يرجع العقد
        /// </summary>
        [HttpPost("CreateContract/{id:int}")]
        [Authorize(Policy = "CreateSupervisionContract")]
        public async Task<ActionResult<SupervisionContractDto>> CreateContract(int id, [FromBody] SupervisionTenderContractFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionTenderContractCommand(id, dto)));
    }
}

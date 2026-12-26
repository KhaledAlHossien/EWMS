using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts.Commands.Cancel;
using Application.Features.EngineeringSupervision.Contracts.Commands.Certify;
using Application.Features.EngineeringSupervision.Contracts.Commands.Create;
using Application.Features.EngineeringSupervision.Contracts.Commands.Delete;
using Application.Features.EngineeringSupervision.Contracts.Commands.ImportItems;
using Application.Features.EngineeringSupervision.Contracts.Commands.ReturnToPreparation;
using Application.Features.EngineeringSupervision.Contracts.Commands.Sign;
using Application.Features.EngineeringSupervision.Contracts.Commands.Terminate;
using Application.Features.EngineeringSupervision.Contracts.Commands.Update;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetAll;
using Application.Features.EngineeringSupervision.Contracts.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.EngineeringSupervision
{
    /// <summary>
    /// فرع الإشراف — العقود (للمشروع عدة عقود). قيد الإعداد ← موقّع بانتظار التصديق ← مصدَّق بانتظار المباشرة، ثم المباشرة وما بعدها
    /// في المرحلة 2. البيانات والبنود تُعدَّل قيد الإعداد فقط.
    /// </summary>
    [ApiController]
    [Route("api/SupervisionContracts")]
    [Authorize]
    public class SupervisionContractsController : ControllerBase
    {
        private const long MaxFileBytes = 5 * 1024 * 1024;
        private readonly IMediator _mediator;

        public SupervisionContractsController(IMediator mediator) => _mediator = mediator;

        /// <summary>بلا بنود ولا تنبيهات (في Get). projectId لعقود مشروع، contractorId لعقود مقاول</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewSupervisionContracts")]
        public async Task<ActionResult<PagedResultDto<SupervisionContractDto>>> GetAll([FromQuery] SupervisionContractFilterDto filter)
            => Ok(await _mediator.Send(new GetSupervisionContractsQuery(filter)));

        [HttpGet("Get/{id:int}")]
        [Authorize(Policy = "ViewSupervisionContracts")]
        public async Task<ActionResult<SupervisionContractDto>> Get(int id)
            => Ok(await _mediator.Send(new GetSupervisionContractByIdQuery(id)));

        /// <summary>terms فارغ = إعدادات الفرع، value فارغ = مجموع البنود</summary>
        [HttpPost("Create")]
        [Authorize(Policy = "CreateSupervisionContract")]
        public async Task<ActionResult<SupervisionContractDto>> Create([FromBody] SupervisionContractFormDto dto)
            => Ok(await _mediator.Send(new CreateSupervisionContractCommand(dto)));

        /// <summary>items القائمة كاملة بترتيبها: ما غاب عنها يُحذف، وبلا id يُضاف</summary>
        [HttpPut("Update/{id:int}")]
        [Authorize(Policy = "EditSupervisionContract")]
        public async Task<ActionResult<SupervisionContractDto>> Update(int id, [FromBody] SupervisionContractFormDto dto)
            => Ok(await _mediator.Send(new UpdateSupervisionContractCommand(id, dto)));

        /// <summary>
        /// بنود العقد من ملف ‎.xlsx (حقل file) تحل محل بنوده كلها. dryRun=true معاينة بلا حفظ؛ false يحفظ الملف كاملاً أو يرفضه (400).
        /// الملف: جدول الكميات المنزَّل بـ forPricing بعد تعبئة أسعاره، أو القالب.
        /// </summary>
        [HttpPost("ImportItems/{id:int}")]
        [Authorize(Policy = "EditSupervisionContract")]
        [RequestSizeLimit(MaxFileBytes + 1024 * 1024)]
        public async Task<ActionResult<SupervisionItemsImportReportDto>> ImportItems(int id, IFormFile? file, [FromQuery] bool dryRun = true)
        {
            if (file == null || file.Length == 0) return BadRequest(new { message = "اختر ملف Excel" });
            if (file.Length > MaxFileBytes) return BadRequest(new { message = "حجم الملف يتجاوز 5MB" });
            await using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;
            return Ok(await _mediator.Send(new ImportSupervisionContractItemsCommand(id, stream, dryRun)));
        }

        /// <summary>تسجيل التوقيع: رقم العقد (إن لم يكن مسجّلاً) وتاريخه</summary>
        [HttpPut("Sign/{id:int}")]
        [Authorize(Policy = "SignSupervisionContract")]
        public async Task<ActionResult<SupervisionContractDto>> Sign(int id, [FromBody] SupervisionContractSignFormDto dto)
            => Ok(await _mediator.Send(new SignSupervisionContractCommand(id, dto)));

        [HttpPut("Certify/{id:int}")]
        [Authorize(Policy = "SignSupervisionContract")]
        public async Task<ActionResult<SupervisionContractDto>> Certify(int id, [FromBody] SupervisionContractCertifyFormDto dto)
            => Ok(await _mediator.Send(new CertifySupervisionContractCommand(id, dto)));

        /// <summary>عقد موقّع أو مصدَّق قبل المباشرة يعود قيد الإعداد لتصحيحه (بسبب)، ويُمسح تاريخا التوقيع والتصديق</summary>
        [HttpPut("ReturnToPreparation/{id:int}")]
        [Authorize(Policy = "SignSupervisionContract")]
        public async Task<ActionResult<SupervisionContractDto>> ReturnToPreparation(int id, [FromBody] SupervisionReasonDto dto)
            => Ok(await _mediator.Send(new ReturnSupervisionContractCommand(id, dto)));

        /// <summary>قبل المباشرة، بسبب، ونهائي</summary>
        [HttpPut("Cancel/{id:int}")]
        [Authorize(Policy = "CloseSupervisionContract")]
        public async Task<ActionResult<SupervisionContractDto>> Cancel(int id, [FromBody] SupervisionReasonDto dto)
            => Ok(await _mediator.Send(new CancelSupervisionContractCommand(id, dto)));

        /// <summary>فسخ عقد موقّع، بسبب، ونهائي</summary>
        [HttpPut("Terminate/{id:int}")]
        [Authorize(Policy = "CloseSupervisionContract")]
        public async Task<ActionResult<SupervisionContractDto>> Terminate(int id, [FromBody] SupervisionReasonDto dto)
            => Ok(await _mediator.Send(new TerminateSupervisionContractCommand(id, dto)));

        /// <summary>قيد الإعداد بلا كفالات ولا مرفقات فقط</summary>
        [HttpDelete("Delete/{id:int}")]
        [Authorize(Policy = "DeleteSupervisionContract")]
        public async Task<IActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteSupervisionContractCommand(id));
            return Ok(new { message = "حُذف العقد" });
        }
    }
}

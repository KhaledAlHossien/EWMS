using Application.DTOs.Request.Common;
using Application.DTOs.Request.Vacations;
using Application.DTOs.Response.Vacations;
using Application.Features.Vacations.Commands.Approve;
using Application.Features.Vacations.Commands.Cancel;
using Application.Features.Vacations.Commands.Create;
using Application.Features.Vacations.Holidays.Queries.PreviewVacationDays;
using Application.Features.Vacations.Queries.ApprovalContext;
using Application.Features.Vacations.Queries.Attachments;
using Application.Features.Vacations.Queries.GetAll;
using Application.Features.Vacations.Queries.GetById;
using Application.Features.Vacations.Queries.GetByUser;
using Application.Features.Vacations.Queries.GetPendingForMe;
using Application.Features.Vacations.Queries.Print;
using Application.Interfaces.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.Vacations
{
    [ApiController]
    [Route("api/Vacations")]
    [Authorize]
    public class VacationsController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IUserService _userService;

        public VacationsController(IMediator mediator, IUserService userService)
        {
            _mediator = mediator;
            _userService = userService;
        }

        // ========== معاينة المدة في نموذج الطلب ==========
        // أيام العمل بعد استثناء الجمعة والعطل الرسمية (لا يحتاج ViewHolidays — يخدم من يقدّم إجازة)
        [HttpGet("PreviewDays")]
        [Authorize(Policy = "CreateVacation")]
        public async Task<ActionResult<VacationDaysPreviewDto>> PreviewDays([FromQuery] DateTime start, [FromQuery] DateTime end)
            => Ok(await _mediator.Send(new PreviewVacationDaysQuery(start, end)));

        // ========== تقديم إجازة ==========
        // ترجع قائمة بعنصر واحد (بقي الشكل كما هو للتوافق مع الواجهة — كان الطلب يُقسَّم سابقاً عند التقديم)
        [HttpPost("Create")]
        [Authorize(Policy = "CreateVacation")]
        [RequestSizeLimit(20 * 1024 * 1024)] // 3 مرفقات × 5MB + بيانات النموذج
        public async Task<ActionResult<List<VacationResponseDto>>> Create(
            [FromForm] CreateVacationRequestDto dto, [FromForm] List<IFormFile>? attachments)
        {
            var currentUserId = _userService.UserId;
            var files = new List<UploadedFileDto>();
            foreach (var file in attachments ?? [])
            {
                using var stream = new MemoryStream();
                await file.CopyToAsync(stream);
                files.Add(new UploadedFileDto(file.FileName, stream.ToArray()));
            }
            return Ok(await _mediator.Send(new CreateVacationCommand(dto, currentUserId, files)));
        }

        // ========== مرفق إجازة (عرض داخل الصفحة، أو تنزيل مع ?download=true) — لمن يرى الإجازة ==========
        [HttpGet("Attachment/{id}")]
        [Authorize(Policy = "AnyVacationView")]
        public async Task<IActionResult> Attachment(int id, [FromQuery] bool download = false)
        {
            var file = await _mediator.Send(new GetVacationAttachmentQuery(id));
            return download
                ? File(file.Content, file.ContentType, file.FileName)
                : File(file.Content, file.ContentType);
        }

        // ========== إلغاء إجازة (من صاحبها، قبل الاعتماد النهائي) ==========
        [HttpPut("Cancel/{id}")]
        [Authorize(Policy = "CancelVacation")]
        public async Task<ActionResult> Cancel(int id)
        {
            await _mediator.Send(new CancelVacationCommand(id));
            return Ok(new { message = "تم إلغاء الإجازة بنجاح" });
        }

        // ========== الموافقة / الرفض ==========
        [HttpPut("Approve/{id}")]
        [Authorize(Policy = "AnyVacationApprove")]
        // المرحلة (الأولى أو النهائية) وحدّ الفرع يفحصهما الـ handler
        public async Task<ActionResult> Approve(
            int id, [FromBody] ApproveVacationRequestDto dto)
        {
            await _mediator.Send(new ApproveVacationCommand(id, dto));
            return Ok(new { message = "تم تحديث حالة الإجازة بنجاح" });
        }

        // ========== الإجازات المعلقة للموافق الحالي ==========
        [HttpGet("PendingForMe")]
        [Authorize(Policy = "AnyVacationApprove")]
        // المرحلة (الأولى أو النهائية) وحدّ الفرع يفحصهما الـ handler
        public async Task<ActionResult<List<VacationResponseDto>>> GetPendingForMe()
            => Ok(await _mediator.Send(new GetPendingVacationsForMeQuery()));

        // ========== «سجل الموظف» قبل القرار — لمن يستطيع اتخاذ القرار على هذا الطلب ==========
        [HttpGet("ApprovalContext/{id}")]
        [Authorize(Policy = "AnyVacationApprove")]
        public async Task<ActionResult<VacationApprovalContextDto>> ApprovalContext(int id)
            => Ok(await _mediator.Send(new GetVacationApprovalContextQuery(id)));

        // ========== نموذج الطباعة (طلب الإجازة الورقي) — حدّه ما يستطيع عرضه ==========
        [HttpGet("Print/{id}")]
        [Authorize(Policy = "PrintVacation")]
        public async Task<ActionResult<VacationPrintDto>> Print(int id)
            => Ok(await _mediator.Send(new GetVacationPrintQuery(id)));

        // ========== تفاصيل إجازة (بعد التحقق من الملكية/النطاق داخل الـ Handler) ==========
        [HttpGet("Get/{id}")]
        [Authorize(Policy = "AnyVacationView")]
        // ViewVacations / ViewDepartmentVacations / ViewBranchVacations / صلاحيات الموافقة — حدّ كل واحدة في VacationAccess
        public async Task<ActionResult<VacationResponseDto>> GetById(int id)
            => Ok(await _mediator.Send(new GetVacationByIdQuery(id)));

        // ========== الإجازات التي تخصني حسب صلاحياتي ==========
        [HttpGet("GetAll")]
        [Authorize(Policy = "AnyVacationView")]
        // إجازاتي + قسمي (ViewDepartmentVacations) + فرعي (ViewBranchVacations أو الموافقة) — في الـ handler
        public async Task<ActionResult<List<VacationResponseDto>>> GetAll()
            => Ok(await _mediator.Send(new GetAllVacationsQuery()));

        // ========== إجازات مستخدم معين (بعد التحقق من الملكية/النطاق داخل الـ Handler) ==========
        [HttpGet("User/{userId}")]
        [Authorize(Policy = "AnyVacationView")]
        // حسب VacationAccess.CanViewUser
        public async Task<ActionResult<List<VacationResponseDto>>> GetByUser(int userId)
            => Ok(await _mediator.Send(new GetVacationsByUserQuery(userId)));

        // ========== إجازاتي أنا ==========
        [HttpGet("My")]
        [Authorize(Policy = "ViewVacations")]
        public async Task<ActionResult<List<VacationResponseDto>>> GetMy()
        {
            var currentUserId = _userService.UserId;
            return Ok(await _mediator.Send(new GetVacationsByUserQuery(currentUserId)));
        }
    }
}

using API.Downloads;
using Application.Features.CentralStudies.Drawings.Queries.DownloadZip;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>
    /// تنزيلات كبيرة برابط قصير العمر (?token= من ZipLink…) بدل ترويسة JWT: المتصفح ينزّلها مباشرة إلى القرص.
    /// الرمز يحدد المستخدم والسجل، والصلاحية والحدّ يُفحصان من جديد عند التنزيل.
    /// </summary>
    [ApiController]
    [Route("api/StudyDownloads")]
    public class StudyDownloadsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyDownloadsController(IMediator mediator) => _mediator = mediator;

        [HttpGet("DrawingsZip")]
        [Authorize(AuthenticationSchemes = DownloadTokenAuthentication.SchemeName, Policy = "AnyStudyArchiveView")]
        public async Task<IActionResult> DrawingsZip()
        {
            var ticket = DownloadTokenAuthentication.TicketOf(HttpContext)
                         ?? throw new UnauthorizedAccessException("رابط التنزيل غير صالح");
            return new ZipDownloadResult(await _mediator.Send(new GetStudyDrawingsZipQuery(ticket), HttpContext.RequestAborted));
        }
    }
}

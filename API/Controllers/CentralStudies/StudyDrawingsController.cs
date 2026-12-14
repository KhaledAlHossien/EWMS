using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.DTOs.Response.Common;
using Application.Features.CentralStudies.ArchitecturalVersions.Commands.Create;
using Application.Features.CentralStudies.ArchitecturalVersions.Commands.Delete;
using Application.Features.CentralStudies.ArchitecturalVersions.Commands.Update;
using Application.Features.CentralStudies.Drawings.Commands.Create;
using Application.Features.CentralStudies.Drawings.Commands.Delete;
using Application.Features.CentralStudies.Drawings.Commands.Review;
using Application.Features.CentralStudies.Drawings.Commands.Update;
using Application.Features.CentralStudies.Drawings.Queries.GetById;
using Application.Features.CentralStudies.Drawings.Queries.GetByProject;
using Application.Features.CentralStudies.Drawings.Queries.ZipLink;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>
    /// مخططات المشاريع (كل الأنواع) ونسخ المعماري. يعدّل المخطط قسمه المُصدِر، وغير المعماري تراجعه ReviewStudyDrawing.
    /// </summary>
    [ApiController]
    [Route("api/StudyDrawings")]
    [Authorize]
    public class StudyDrawingsController : ControllerBase
    {
        private readonly IMediator _mediator;
        public StudyDrawingsController(IMediator mediator) => _mediator = mediator;

        /// <summary>kind اختياري: 1 معماري، 2 إنشائي، 3 كهرباء وميكانيك، 4 داخلي، 5 تقني</summary>
        [HttpGet("ByProject/{projectId}")]
        [Authorize(Policy = "ViewStudyDrawings")]
        public async Task<ActionResult<List<StudyDrawingDto>>> ByProject(int projectId, [FromQuery] int? kind)
            => Ok(await _mediator.Send(new GetStudyDrawingsQuery(projectId, kind)));

        /// <summary>المخطط مع نسخه (للمعماري) واعتماداتها</summary>
        /// <summary>
        /// رابط تنزيل كل مخططات المشروع بملف ZIP (?kind= لنوع واحد) — لمن يرى المخططات ولمكتب الطباعة والأرشفة.
        /// تفتح الواجهة Url المعاد بالتنقل المباشر خلال دقيقتين (StudyDownloads/DrawingsZip).
        /// </summary>
        [HttpPost("ZipLink/{projectId}")]
        [Authorize(Policy = "AnyStudyArchiveView")]
        public async Task<ActionResult<DownloadLinkDto>> ZipLink(int projectId, [FromQuery] int? kind)
            => Ok(await _mediator.Send(new GetStudyDrawingsZipLinkQuery(projectId, kind)));

        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewStudyDrawings")]
        public async Task<ActionResult<StudyDrawingDto>> Get(int id) => Ok(await _mediator.Send(new GetStudyDrawingQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateStudyDrawing")]
        public async Task<ActionResult<StudyDrawingDto>> Create([FromBody] StudyDrawingFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyDrawingCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditStudyDrawing")]
        public async Task<ActionResult<StudyDrawingDto>> Update(int id, [FromBody] StudyDrawingFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyDrawingCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteStudyDrawing")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteStudyDrawingCommand(id));
            return Ok(new { message = "تم حذف المخطط" });
        }

        /// <summary>اعتماد مخطط غير معماري بانتظار المراجعة أو رفضه (السبب مطلوب للرفض)</summary>
        [HttpPut("Review/{id}")]
        [Authorize(Policy = "ReviewStudyDrawing")]
        public async Task<ActionResult<StudyDrawingDto>> Review(int id, [FromBody] StudyDrawingReviewDto dto)
            => Ok(await _mediator.Send(new ReviewStudyDrawingCommand(id, dto)));

        // ════════ نسخ المعماري (Draft-N) ════════

        [HttpPost("Versions/{drawingId}")]
        [Authorize(Policy = "CreateArchitecturalVersion")]
        public async Task<ActionResult<StudyDrawingDto>> CreateVersion(int drawingId, [FromBody] ArchitecturalVersionFormDto dto)
            => Ok(await _mediator.Send(new CreateArchitecturalVersionCommand(drawingId, dto)));

        [HttpPut("Version/{id}")]
        [Authorize(Policy = "EditArchitecturalVersion")]
        public async Task<ActionResult<StudyDrawingDto>> UpdateVersion(int id, [FromBody] ArchitecturalVersionFormDto dto)
            => Ok(await _mediator.Send(new UpdateArchitecturalVersionCommand(id, dto)));

        [HttpDelete("Version/{id}")]
        [Authorize(Policy = "DeleteArchitecturalVersion")]
        public async Task<ActionResult<StudyDrawingDto>> DeleteVersion(int id)
            => Ok(await _mediator.Send(new DeleteArchitecturalVersionCommand(id)));
    }
}

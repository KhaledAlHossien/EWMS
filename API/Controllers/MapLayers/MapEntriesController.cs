using API.Filters;
using Application.DTOs.Request.Common;
using Application.DTOs.Request.MapLayers;
using Application.DTOs.Response.MapLayers;
using Application.Features.MapLayers.Entries.Commands.Create;
using Application.Features.MapLayers.Entries.Commands.Delete;
using Application.Features.MapLayers.Entries.Commands.Update;
using Application.Features.MapLayers.Entries.Queries.GetSiteEntries;
using Application.Features.MapLayers.EntryFiles.Commands.DeletePending;
using Application.Features.MapLayers.EntryFiles.Commands.Upload;
using Application.Features.MapLayers.EntryFiles.Queries.Get;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.MapLayers
{
    /// <summary>سجلات الطبقات على المواقع: الحد قسمي، أو فرعي مع ViewBranchMapEntries، أو الكل لنظرة المؤسسة</summary>
    [ApiController]
    [Route("api/MapEntries")]
    [Authorize]
    public class MapEntriesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public MapEntriesController(IMediator mediator) => _mediator = mediator;

        /// <summary>سجلات الموقع التي أراها، والطبقات التي أستطيع الإضافة إليها بحقولها</summary>
        [HttpGet("Site/{siteId}")]
        [Authorize(Policy = "AnyMapEntryView")]
        public async Task<ActionResult<SiteEntriesDto>> Site(int siteId) => Ok(await _mediator.Send(new GetSiteEntriesQuery(siteId)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateMapEntry")]
        public async Task<ActionResult<MapEntryDto>> Create([FromBody] MapEntryRequestDto dto)
            => Ok(await _mediator.Send(new CreateMapEntryCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditMapEntry")]
        public async Task<ActionResult<MapEntryDto>> Update(int id, [FromBody] MapEntryRequestDto dto)
            => Ok(await _mediator.Send(new UpdateMapEntryCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteMapEntry")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteMapEntryCommand(id));
            return Ok(new { message = "تم حذف السجل" });
        }

        // ════════ حقل «ملفات»: الملف يُرفع معلّقاً، ويُربط بالسجل حين يُحفظ بمعرّفه في قيمة الحقل ════════

        /// <summary>رفع ملف واحد (file) لحقل ملفات — الحجم من إعداد الحقل ضمن سقف النظام، والنوع من محتوى الملف</summary>
        [HttpPost("Files")]
        [Authorize(Policy = "AnyMapEntryWrite")]
        [MapFileUploadLimit]
        public async Task<ActionResult<MapEntryFileDto>> Upload([FromQuery] int fieldId, IFormFile? file)
        {
            if (file == null) throw new InvalidOperationException("اختر ملفاً");
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            return Ok(await _mediator.Send(new UploadMapEntryFileCommand(fieldId, new UploadedFileDto(file.FileName, stream.ToArray()))));
        }

        /// <summary>معاينة الصورة/PDF داخل الصفحة، أو التنزيل (?download=true) — باقي الصيغ تُنزَّل دائماً</summary>
        [HttpGet("File/{id}")]
        [Authorize(Policy = "AnyMapEntryView")]
        public async Task<IActionResult> GetFile(int id, [FromQuery] bool download = false)
        {
            var file = await _mediator.Send(new GetMapEntryFileQuery(id));
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return download || !file.Previewable
                ? File(file.Content, file.ContentType, file.FileName)
                : File(file.Content, file.ContentType);
        }

        /// <summary>حذف ملف معلّق رفعه المستخدم ولم يحفظ سجله بعد</summary>
        [HttpDelete("File/{id}")]
        [Authorize(Policy = "AnyMapEntryWrite")]
        public async Task<ActionResult> DeletePendingFile(int id)
        {
            await _mediator.Send(new DeletePendingMapEntryFileCommand(id));
            return Ok(new { message = "تم حذف الملف" });
        }
    }
}

using Application.DTOs.Request.MapLayers;
using Application.DTOs.Response.MapLayers;
using Application.Features.MapLayers.EntryFiles.Queries.GetFileOptions;
using Application.Features.MapLayers.Layers.Commands.Create;
using Application.Features.MapLayers.Layers.Commands.Delete;
using Application.Features.MapLayers.Layers.Commands.DeleteField;
using Application.Features.MapLayers.Layers.Commands.RestoreField;
using Application.Features.MapLayers.Layers.Commands.Update;
using Application.Features.MapLayers.Layers.Queries.GetAll;
using Application.Features.MapLayers.Layers.Queries.GetById;
using Application.Features.MapLayers.Layers.Queries.GetFieldUsage;
using Application.Features.MapLayers.Layers.Queries.GetSources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.MapLayers
{
    /// <summary>
    /// طبقات خرائط الفروع وحقولها (1.2.0): الطبقة ملك الفرع — الحد طبقات فرعي (والكل لنظرة المؤسسة) داخل الـ handler.
    /// القراءة لمن يديرها أو يعمل على سجلاتها (AnyMapLayerRead).
    /// </summary>
    [ApiController]
    [Route("api/MapLayers")]
    [Authorize]
    public class MapLayersController : ControllerBase
    {
        private readonly IMediator _mediator;

        public MapLayersController(IMediator mediator) => _mediator = mediator;

        /// <summary>branchId لنظرة المؤسسة فقط (فارغ = كل الفروع)</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "AnyMapLayerRead")]
        public async Task<ActionResult<List<MapLayerDefinitionDto>>> GetAll([FromQuery] int? branchId, [FromQuery] bool includeInactive = true)
            => Ok(await _mediator.Send(new GetMapLayersQuery(branchId, includeInactive)));

        /// <summary>مصادر بيانات النظام وفلاترها من بيانات الفرع (branchId لنظرة المؤسسة) — لنموذج الطبقة</summary>
        [HttpGet("Sources")]
        [Authorize(Policy = "AnyMapLayerRead")]
        public async Task<ActionResult<List<MapSourceDto>>> Sources([FromQuery] int? branchId) => Ok(await _mediator.Send(new GetMapSourcesQuery(branchId)));

        /// <summary>سقف حجم الملف ومجموعات الصيغ — لمنشئ حقول الملفات ونموذج السجل</summary>
        [HttpGet("FileOptions")]
        [Authorize(Policy = "AnyMapLayerRead")]
        public async Task<ActionResult<MapFileOptionsDto>> FileOptions() => Ok(await _mediator.Send(new GetMapFileOptionsQuery()));

        [HttpGet("Get/{id}")]
        [Authorize(Policy = "AnyMapLayerRead")]
        public async Task<ActionResult<MapLayerDefinitionDto>> Get(int id) => Ok(await _mediator.Send(new GetMapLayerQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateMapLayer")]
        public async Task<ActionResult<MapLayerDefinitionDto>> Create([FromBody] MapLayerRequestDto dto)
            => Ok(await _mediator.Send(new CreateMapLayerCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditMapLayer")]
        public async Task<ActionResult<MapLayerDefinitionDto>> Update(int id, [FromBody] MapLayerRequestDto dto)
            => Ok(await _mediator.Send(new UpdateMapLayerCommand(id, dto)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteMapLayer")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteMapLayerCommand(id));
            return Ok(new { message = "تم حذف الطبقة" });
        }

        /// <summary>عدد السجلات التي لها قيمة في الحقل — قبل حذفه</summary>
        [HttpGet("FieldUsage/{fieldId}")]
        [Authorize(Policy = "EditMapLayer")]
        public async Task<ActionResult<FieldUsageDto>> FieldUsage(int fieldId) => Ok(await _mediator.Send(new GetFieldUsageQuery(fieldId)));

        /// <summary>حذف حقل: بلا قيم يُحذف؛ له قيم: purge=false يخفيه (تبقى القيم)، purge=true يحذفه مع قيمه نهائياً</summary>
        [HttpDelete("Field/{fieldId}")]
        [Authorize(Policy = "EditMapLayer")]
        public async Task<ActionResult<MapLayerDefinitionDto>> DeleteField(int fieldId, [FromQuery] bool purge = false)
            => Ok(await _mediator.Send(new DeleteMapLayerFieldCommand(fieldId, purge)));

        [HttpPut("Field/{fieldId}/Restore")]
        [Authorize(Policy = "EditMapLayer")]
        public async Task<ActionResult<MapLayerDefinitionDto>> RestoreField(int fieldId) => Ok(await _mediator.Send(new RestoreMapLayerFieldCommand(fieldId)));
    }
}

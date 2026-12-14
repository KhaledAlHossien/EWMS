using Application.DTOs.Request.Maintenance;
using Application.DTOs.Response.Common;
using Application.DTOs.Response.Maintenance;
using Application.Features.Maintenance.Tasks.Commands.Assign;
using Application.Features.Maintenance.Tasks.Commands.Create;
using Application.Features.Maintenance.Tasks.Commands.Delete;
using Application.Features.Maintenance.Tasks.Commands.Update;
using Application.Features.Maintenance.Tasks.Queries.GetAll;
using Application.Features.Maintenance.Tasks.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.Maintenance
{
    /// <summary>
    /// مهام الصيانة: صلاحية منفصلة لكل عملية، والنطاق
    /// (صاحب المهمة / رئيس قسمه / السوبر ادمن) يُفحص داخل المعالج.
    /// </summary>
    [ApiController]
    [Route("api/MaintenanceTasks")]
    [Authorize]
    public class MaintenanceTasksController : ControllerBase
    {
        private readonly IMediator _mediator;

        public MaintenanceTasksController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>userId اختياري: لرئيس القسم كي يعرض مهام موظف معيّن</summary>
        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewMaintenanceTasks")]
        public async Task<ActionResult<PagedResultDto<MaintenanceTaskResponseDto>>> GetAll(
            [FromQuery] int? userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
            => Ok(await _mediator.Send(new GetMaintenanceTasksQuery(userId, page, pageSize)));

        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewMaintenanceTasks")]
        public async Task<ActionResult<MaintenanceTaskResponseDto>> GetById(int id)
            => Ok(await _mediator.Send(new GetMaintenanceTaskByIdQuery(id)));

        [HttpPost("Create")]
        [Authorize(Policy = "CreateMaintenanceTask")]
        public async Task<ActionResult<MaintenanceTaskResponseDto>> Create([FromBody] SaveMaintenanceTaskDto dto)
            => Ok(await _mediator.Send(new CreateMaintenanceTaskCommand(dto)));

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditMaintenanceTask")]
        public async Task<ActionResult<MaintenanceTaskResponseDto>> Update(int id, [FromBody] SaveMaintenanceTaskDto dto)
            => Ok(await _mediator.Send(new UpdateMaintenanceTaskCommand(id, dto)));

        [HttpPut("Assign/{id}")]
        [Authorize(Policy = "AssignMaintenanceTask")]
        public async Task<ActionResult<MaintenanceTaskResponseDto>> Assign(int id, [FromBody] AssignMaintenanceDto dto)
            => Ok(await _mediator.Send(new AssignMaintenanceTaskCommand(id, dto.UserId)));

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteMaintenanceTask")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteMaintenanceTaskCommand(id));
            return Ok(new { message = "تم حذف المهمة بنجاح" });
        }
    }
}

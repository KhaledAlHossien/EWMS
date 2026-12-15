using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using Application.Features.Departments.Commands.Create;
using Application.Features.Departments.Commands.Delete;
using Application.Features.Departments.Commands.Update;
using Application.Features.Departments.Queries.GetAll;
using Application.Features.Departments.Queries.GetById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.Organization
{
    [ApiController]
    [Route("api/Department")]
    [Authorize]
    public class DepartmentsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DepartmentsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("Create")]
        [Authorize(Policy = "CreateDepartment")]
        public async Task<ActionResult<DepartmentResponseDto>> Create([FromForm] CreateDepartmentRequestDto dto)
        {
            var result = await _mediator.Send(new CreateDepartmentCommand(dto));
            return Ok(result);
        }

        [HttpPut("Update/{id}")]
        [Authorize(Policy = "EditDepartment")]
        public async Task<ActionResult<DepartmentResponseDto>> Update(int id, [FromForm] UpdateDepartmentRequestDto dto)
        {
            var result = await _mediator.Send(new UpdateDepartmentCommand(id, dto));
            return Ok(result);
        }

        [HttpDelete("Delete/{id}")]
        [Authorize(Policy = "DeleteDepartment")]
        public async Task<ActionResult> Delete(int id)
        {
            await _mediator.Send(new DeleteDepartmentCommand(id));
            return Ok(new { message = "تم حذف القسم بنجاح" });
        }

        [HttpGet("Get/{id}")]
        [Authorize(Policy = "ViewDepartments")]
        public async Task<ActionResult<DepartmentResponseDto>> GetById(int id)
        {
            var result = await _mediator.Send(new GetDepartmentByIdQuery(id));
            return Ok(result);
        }

        [HttpGet("GetAll")]
        [Authorize(Policy = "ViewDepartments")]
        public async Task<ActionResult<List<DepartmentResponseDto>>> GetAll([FromQuery] string? kinds = null)
        {
            var result = await _mediator.Send(new GetAllDepartmentsQuery(kinds));
            return Ok(result);
        }
    }
}

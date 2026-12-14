using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies.Lookups;
using Application.Features.CentralStudies.Lookups.Catalogs.Commands.Create;
using Application.Features.CentralStudies.Lookups.Catalogs.Commands.Delete;
using Application.Features.CentralStudies.Lookups.Catalogs.Commands.Update;
using Application.Features.CentralStudies.Lookups.Catalogs.Queries.GetAll;
using Application.Features.CentralStudies.Lookups.CoordinationHeads.Queries.GetCoordinationHeads;
using Application.Features.CentralStudies.Lookups.Employees.Queries.GetEmployees;
using Application.Features.CentralStudies.Lookups.Enums.Queries.GetEnums;
using Application.Features.CentralStudies.Lookups.StudyBranches.Commands.Create;
using Application.Features.CentralStudies.Lookups.StudyBranches.Commands.Delete;
using Application.Features.CentralStudies.Lookups.StudyBranches.Commands.Update;
using Application.Features.CentralStudies.Lookups.StudyBranches.Queries.GetAll;
using Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Create;
using Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Delete;
using Application.Features.CentralStudies.Lookups.SubBeneficiaries.Commands.Update;
using Application.Features.CentralStudies.Lookups.SubBeneficiaries.Queries.GetAll;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers.CentralStudies
{
    /// <summary>
    /// فرع الدراسات — القوائم: أنواع المراحل، أنواع المرفقات، الاختصاصات الهندسية، الجهات المستفيدة، وقيم التعدادات للواجهة.
    /// العرض ViewStudyLookups، والإدارة Create/Edit/DeleteStudyLookup.
    /// </summary>
    [ApiController]
    [Route("api/StudyLookups")]
    [Authorize]
    public class StudyLookupsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public StudyLookupsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>كل تعدادات فرع الدراسات: القيمة الرقمية واسمها العربي</summary>
        [HttpGet("Enums")]
        [Authorize(Policy = "ViewStudyLookups")]
        public async Task<ActionResult<Dictionary<string, List<StudyEnumValueDto>>>> Enums()
            => Ok(await _mediator.Send(new GetStudyEnumsQuery()));

        /// <summary>
        /// موظفو فرع الدراسة النشطون لقوائم الاختيار: id، fullName، departmentId، departmentName، officeId، officeName فقط.
        /// branchId لمن يتصفح المؤسسة (غيره فرعه دائماً)، departmentId لموظفي قسم واحد (إضافة أعضاء القسم المشارك).
        /// </summary>
        [HttpGet("Employees")]
        [Authorize(Policy = "AnyStudyEmployeePick")]
        public async Task<ActionResult<List<StudyEmployeeDto>>> Employees([FromQuery] int? branchId, [FromQuery] int? departmentId)
            => Ok(await _mediator.Send(new GetStudyEmployeesQuery(branchId, departmentId)));

        /// <summary>رؤساء قسم التنسيق والارتباط (من يملك التوقيع بصفته): اختيار مدير مشروع الفرع الجغرافي. branchId لمن يتصفح المؤسسة</summary>
        [HttpGet("CoordinationHeads")]
        [Authorize(Policy = "AnyStudyCoordinationPick")]
        public async Task<ActionResult<List<StudyPersonDto>>> CoordinationHeads([FromQuery] int? branchId)
            => Ok(await _mediator.Send(new GetCoordinationHeadsQuery(branchId)));

        // ════════ أفرع الدراسات (المركزية والأفرع الجغرافية) ════════

        /// <summary>أفرع الدراسات في فرع المستخدم (أو كل الفروع لنظرة المؤسسة، وbranchId يصفّي) — لاختيار فرع الدراسة في الطلب</summary>
        [HttpGet("StudyBranches/GetAll")]
        [Authorize(Policy = "AnyStudyBranchPick")]
        public async Task<ActionResult<List<StudyBranchDto>>> GetStudyBranches([FromQuery] int? branchId, [FromQuery] bool activeOnly = false)
            => Ok(await _mediator.Send(new GetStudyBranchesQuery(branchId, activeOnly)));

        [HttpPost("StudyBranches/Create")]
        [Authorize(Policy = "CreateStudyLookup")]
        public async Task<ActionResult<StudyBranchDto>> CreateStudyBranch([FromBody] StudyBranchFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyBranchCommand(dto)));

        [HttpPut("StudyBranches/Update/{id}")]
        [Authorize(Policy = "EditStudyLookup")]
        public async Task<ActionResult<StudyBranchDto>> UpdateStudyBranch(int id, [FromBody] StudyBranchFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyBranchCommand(id, dto)));

        [HttpDelete("StudyBranches/Delete/{id}")]
        [Authorize(Policy = "DeleteStudyLookup")]
        public async Task<ActionResult> DeleteStudyBranch(int id)
        {
            await _mediator.Send(new DeleteStudyBranchCommand(id));
            return Ok(new { message = "تم حذف فرع الدراسة" });
        }

        // ════════ أنواع المرفقات ════════

        [HttpGet("AttachmentTypes/GetAll")]
        [Authorize(Policy = "AnyStudyView")]
        public async Task<ActionResult<List<StudyLookupDto>>> GetAttachmentTypes([FromQuery] bool activeOnly = false)
            => Ok(await _mediator.Send(new GetStudyLookupsQuery(StudyLookupKind.AttachmentType, activeOnly)));

        [HttpPost("AttachmentTypes/Create")]
        [Authorize(Policy = "CreateStudyLookup")]
        public async Task<ActionResult<StudyLookupDto>> CreateAttachmentType([FromBody] StudyLookupFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyLookupCommand(StudyLookupKind.AttachmentType, dto)));

        [HttpPut("AttachmentTypes/Update/{id}")]
        [Authorize(Policy = "EditStudyLookup")]
        public async Task<ActionResult<StudyLookupDto>> UpdateAttachmentType(int id, [FromBody] StudyLookupFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyLookupCommand(StudyLookupKind.AttachmentType, id, dto)));

        [HttpDelete("AttachmentTypes/Delete/{id}")]
        [Authorize(Policy = "DeleteStudyLookup")]
        public async Task<ActionResult> DeleteAttachmentType(int id)
        {
            await _mediator.Send(new DeleteStudyLookupCommand(StudyLookupKind.AttachmentType, id));
            return Ok(new { message = "تم حذف نوع المرفق" });
        }

        // ════════ الجهات المستفيدة ════════

        [HttpGet("Beneficiaries/GetAll")]
        [Authorize(Policy = "AnyStudyBeneficiaryPick")]
        public async Task<ActionResult<List<StudyLookupDto>>> GetBeneficiaries([FromQuery] bool activeOnly = false)
            => Ok(await _mediator.Send(new GetStudyLookupsQuery(StudyLookupKind.Beneficiary, activeOnly)));

        [HttpPost("Beneficiaries/Create")]
        [Authorize(Policy = "CreateStudyLookup")]
        public async Task<ActionResult<StudyLookupDto>> CreateBeneficiary([FromBody] StudyLookupFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyLookupCommand(StudyLookupKind.Beneficiary, dto)));

        [HttpPut("Beneficiaries/Update/{id}")]
        [Authorize(Policy = "EditStudyLookup")]
        public async Task<ActionResult<StudyLookupDto>> UpdateBeneficiary(int id, [FromBody] StudyLookupFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyLookupCommand(StudyLookupKind.Beneficiary, id, dto)));

        [HttpDelete("Beneficiaries/Delete/{id}")]
        [Authorize(Policy = "DeleteStudyLookup")]
        public async Task<ActionResult> DeleteBeneficiary(int id)
        {
            await _mediator.Send(new DeleteStudyLookupCommand(StudyLookupKind.Beneficiary, id));
            return Ok(new { message = "تم حذف الجهة المستفيدة" });
        }

        // ════════ الجهات الفرعية (تتبع جهة مستفيدة رئيسية) ════════

        /// <summary>الجهات الفرعية — mainBeneficiaryId لقائمة الطلب بعد اختيار الجهة الرئيسية، activeOnly = الفعّالة وجهتها الرئيسية فعّالة</summary>
        [HttpGet("SubBeneficiaries/GetAll")]
        [Authorize(Policy = "AnyStudyBeneficiaryPick")]
        public async Task<ActionResult<List<StudySubBeneficiaryDto>>> GetSubBeneficiaries([FromQuery] int? mainBeneficiaryId, [FromQuery] bool activeOnly = false)
            => Ok(await _mediator.Send(new GetStudySubBeneficiariesQuery(mainBeneficiaryId, activeOnly)));

        [HttpPost("SubBeneficiaries/Create")]
        [Authorize(Policy = "CreateStudyLookup")]
        public async Task<ActionResult<StudySubBeneficiaryDto>> CreateSubBeneficiary([FromBody] StudySubBeneficiaryFormDto dto)
            => Ok(await _mediator.Send(new CreateStudySubBeneficiaryCommand(dto)));

        [HttpPut("SubBeneficiaries/Update/{id}")]
        [Authorize(Policy = "EditStudyLookup")]
        public async Task<ActionResult<StudySubBeneficiaryDto>> UpdateSubBeneficiary(int id, [FromBody] StudySubBeneficiaryFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudySubBeneficiaryCommand(id, dto)));

        [HttpDelete("SubBeneficiaries/Delete/{id}")]
        [Authorize(Policy = "DeleteStudyLookup")]
        public async Task<ActionResult> DeleteSubBeneficiary(int id)
        {
            await _mediator.Send(new DeleteStudySubBeneficiaryCommand(id));
            return Ok(new { message = "تم حذف الجهة الفرعية" });
        }

        // ════════ الاختصاصات الهندسية ════════

        [HttpGet("Disciplines/GetAll")]
        [Authorize(Policy = "ViewStudyLookups")]
        public async Task<ActionResult<List<StudyLookupDto>>> GetDisciplines([FromQuery] bool activeOnly = false)
            => Ok(await _mediator.Send(new GetStudyLookupsQuery(StudyLookupKind.Discipline, activeOnly)));

        [HttpPost("Disciplines/Create")]
        [Authorize(Policy = "CreateStudyLookup")]
        public async Task<ActionResult<StudyLookupDto>> CreateDiscipline([FromBody] StudyLookupFormDto dto)
            => Ok(await _mediator.Send(new CreateStudyLookupCommand(StudyLookupKind.Discipline, dto)));

        [HttpPut("Disciplines/Update/{id}")]
        [Authorize(Policy = "EditStudyLookup")]
        public async Task<ActionResult<StudyLookupDto>> UpdateDiscipline(int id, [FromBody] StudyLookupFormDto dto)
            => Ok(await _mediator.Send(new UpdateStudyLookupCommand(StudyLookupKind.Discipline, id, dto)));

        [HttpDelete("Disciplines/Delete/{id}")]
        [Authorize(Policy = "DeleteStudyLookup")]
        public async Task<ActionResult> DeleteDiscipline(int id)
        {
            await _mediator.Send(new DeleteStudyLookupCommand(StudyLookupKind.Discipline, id));
            return Ok(new { message = "تم حذف الاختصاص" });
        }
    }
}

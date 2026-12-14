using Application.Common;
using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.Responses;
using Application.Features.CentralStudies.StartOrders;
using Application.Helper.Profiles;
using AutoMapper;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Enums.CentralStudiesBranch;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// مدير المشروع من خارج النظام (2026-12-12): المدير موظف أو اسم، لا الاثنان — من المدير المقترح في الرد إلى أمر البدء إلى المشروع.
/// الاسم للعرض والطباعة: لا يطابق أحداً في الرؤية ولا يتلقى إشعارات.
/// </summary>
public class StudyExternalManagerTests
{
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<CentralStudiesProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static StudyResponseFormDto ResponseForm(int? managerId, string? name) => new()
    {
        AssignmentId = 1,
        ResponseDate = new DateTime(2026, 12, 1),
        Recommendation = (int)StudyRecommendation.Accept,
        ProposedManagerUserId = managerId,
        ProposedExternalManagerName = name
    };

    private static StudyStartOrderFormDto OrderForm(int? managerId, string? name) => new()
    {
        CompetentDepartmentId = 1,
        ProjectManagerUserId = managerId,
        OrderDate = new DateTime(2026, 12, 1),
        StudyStartDate = new DateTime(2026, 12, 1),
        StudyDeadline = new DateTime(2027, 1, 1),
        ExternalManagerName = name
    };

    private static StudyProjectFormDto ProjectForm(int? managerId, string? name) => new()
    {
        Name = "مشروع",
        PlannedStartDate = new DateTime(2026, 12, 1),
        PlannedEndDate = new DateTime(2027, 1, 1),
        ManagerUserId = managerId,
        ExternalManagerName = name
    };

    private static IEnumerable<string> Errors<T>(FluentValidation.IValidator<T> validator, T dto) =>
        validator.Validate(dto).Errors.Select(e => e.ErrorMessage);

    [Fact]
    public void The_proposed_manager_is_an_employee_or_an_outside_name_or_nothing()
    {
        var validator = new StudyResponseFormValidator();
        Assert.DoesNotContain(StudyRules.ProposedManagerBoth, Errors(validator, ResponseForm(5, null)));
        Assert.DoesNotContain(StudyRules.ProposedManagerBoth, Errors(validator, ResponseForm(null, "م. سامر")));
        Assert.DoesNotContain(StudyRules.ProposedManagerBoth, Errors(validator, ResponseForm(null, null)));
        Assert.Contains(StudyRules.ProposedManagerBoth, Errors(validator, ResponseForm(5, "م. سامر")));
        Assert.Contains("اسم مدير المشروع المقترح لا يتجاوز 200 حرف", Errors(validator, ResponseForm(null, new string('أ', 201))));

        var outside = new StudyAssignmentResponse { ProposedManagerUserId = 9 };
        StudyResponseSupport.Apply(ResponseForm(null, "  م. سامر  "), outside);
        Assert.Equal((null, "م. سامر"), (outside.ProposedManagerUserId, outside.ProposedExternalManagerName));
        var dto = _mapper.Map<StudyResponseDto>(outside);
        Assert.Equal(("م. سامر", "م. سامر"), (dto.ProposedManagerName, dto.ProposedExternalManagerName));

        var employee = new StudyAssignmentResponse { ProposedExternalManagerName = "قديم" };
        StudyResponseSupport.Apply(ResponseForm(5, null), employee);
        Assert.Equal((5, null), (employee.ProposedManagerUserId, employee.ProposedExternalManagerName));
    }

    [Fact]
    public void A_start_order_needs_exactly_one_manager()
    {
        var validator = new StudyStartOrderFormValidator();
        Assert.Contains(StudyRules.ManagerMissing, Errors(validator, OrderForm(null, null)));
        Assert.Contains(StudyRules.ManagerMissing, Errors(validator, OrderForm(null, "   ")));
        Assert.Contains(StudyRules.ManagerBoth, Errors(validator, OrderForm(3, "م. سامر")));
        Assert.True(validator.Validate(OrderForm(3, null)).IsValid);
        Assert.True(validator.Validate(OrderForm(null, "م. سامر")).IsValid);
        Assert.Contains("اسم مدير المشروع الخارجي لا يتجاوز 200 حرف", Errors(validator, OrderForm(null, new string('أ', 201))));
        Assert.True(validator.Validate(OrderForm(null, "  " + new string('أ', 200) + "  ")).IsValid);
    }

    [Fact]
    public void Apply_keeps_one_manager_and_the_dto_shows_its_name()
    {
        var order = new StudyStartOrder { ProjectManagerUserId = 3 };
        StudyStartOrderSupport.Apply(OrderForm(null, "  م. سامر  "), order);
        Assert.Equal((null, "م. سامر"), (order.ProjectManagerUserId, order.ExternalManagerName));
        var dto = _mapper.Map<StudyStartOrderDto>(order);
        Assert.Equal((null, "م. سامر", "م. سامر"), (dto.ProjectManagerUserId, dto.ProjectManagerName, dto.ExternalManagerName));

        StudyStartOrderSupport.Apply(OrderForm(3, null), order);
        Assert.Equal((3, null), (order.ProjectManagerUserId, order.ExternalManagerName));

        var project = _mapper.Map<StudyProjectDto>(new StudyProject { ExternalManagerName = "س" });
        Assert.Equal((null, "س"), (project.ManagerUserId, project.ManagerName));
        var withEmployee = _mapper.Map<StudyProjectDto>(new StudyProject { ManagerUserId = 4, Manager = new User { FullName = "موظف", Email = "y@example.invalid", PasswordHash = "x", RoleId = 1 } });
        Assert.Equal((4, "موظف", null), (withEmployee.ManagerUserId, withEmployee.ManagerName, withEmployee.ExternalManagerName));
    }

    [Fact]
    public void The_project_form_checks_only_the_name_length()
    {
        var validator = new StudyProjectFormValidator();
        Assert.True(validator.Validate(ProjectForm(null, null)).IsValid);
        Assert.True(validator.Validate(ProjectForm(4, null)).IsValid);
        Assert.True(validator.Validate(ProjectForm(null, "م. سامر")).IsValid);
        // الإنشاء يهمل الحقلين، فالاثنان معاً يُرفضان في معالج التعديل لا في المحقّق المشترك
        Assert.True(validator.Validate(ProjectForm(4, "م. سامر")).IsValid);
        Assert.Equal((4, "م. سامر"), StudyRules.ManagerChoice(4, " م. سامر "));
        Assert.Equal(["اسم مدير المشروع الخارجي لا يتجاوز 200 حرف"], Errors(validator, ProjectForm(null, new string('أ', 201))));

        Assert.Equal((null, null), StudyRules.ManagerChoice(0, "  "));
        Assert.Equal((4, null), StudyRules.ManagerChoice(4, null));
    }

    [Fact]
    public void The_activity_log_line_names_the_new_manager()
    {
        Assert.Null(StudyRules.ManagerChange(3, null, 3, null, "موظف"));
        Assert.Null(StudyRules.ManagerChange(null, "س", null, "س", null));
        Assert.Equal("مدير المشروع: س (من خارج النظام)", StudyRules.ManagerChange(3, null, null, "س", null));
        Assert.Equal("مدير المشروع: موظف", StudyRules.ManagerChange(null, "س", 3, null, "موظف"));
    }

    [Fact]
    public void An_outside_manager_gives_nobody_a_full_view_or_a_notification()
    {
        var user = new User { Id = 7, BranchId = 1, FullName = "م. سامر", Email = "x@example.invalid", PasswordHash = "x", RoleId = 1 };
        var viewer = new Viewer(user, new HashSet<string> { "ViewStudyProjects" });
        var outside = new StudyProject { ExternalManagerName = "م. سامر" };

        Assert.False(ProjectScope.For(viewer, outside).IsFull);
        Assert.Empty(StudyRules.ManagerRecipients(outside));
        Assert.True(ProjectScope.For(viewer, new StudyProject { ManagerUserId = 7 }).IsFull);
        Assert.Equal([7], StudyRules.ManagerRecipients(new StudyProject { ManagerUserId = 7 }));
    }
}

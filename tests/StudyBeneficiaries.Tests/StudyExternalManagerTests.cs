using Application.Common;
using Application.DTOs.Request;
using Application.DTOs.Response;
using Application.Features.CentralStudies;
using Application.Features.CentralStudies.Projects;
using Application.Features.CentralStudies.StartOrders;
using Application.Helper.Profiles;
using AutoMapper;
using Domain.Entities;
using Domain.Entities.CentralStudiesBranch;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>
/// مدير المشروع من الجهة الخارجية (2026-12-12): اسم وجهة نصيان اختياريان في أمر البدء والمشروع، للعرض والطباعة فقط.
/// المدير المسؤول في النظام (ManagerUserId) لا يتغيّر ولا يتأثر بهما.
/// </summary>
public class StudyExternalManagerTests
{
    private readonly IMapper _mapper = new MapperConfiguration(c => c.AddProfile<CentralStudiesProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static StudyStartOrderFormDto OrderForm(string? name, string? party) => new()
    {
        CompetentDepartmentId = 1, ProjectManagerUserId = 1,
        OrderDate = new DateTime(2026, 12, 1), StudyStartDate = new DateTime(2026, 12, 1), StudyDeadline = new DateTime(2027, 1, 1),
        ExternalManagerName = name, ExternalManagerParty = party
    };

    private static StudyProjectFormDto ProjectForm(string? name, string? party) => new()
    {
        Name = "مشروع", PlannedStartDate = new DateTime(2026, 12, 1), PlannedEndDate = new DateTime(2027, 1, 1),
        ExternalManagerName = name, ExternalManagerParty = party
    };

    [Fact]
    public void A_start_order_without_the_fields_keeps_them_null()
    {
        var order = new StudyStartOrder { ExternalManagerName = "قديم", ExternalManagerParty = "جهة" };
        StudyStartOrderSupport.Apply(OrderForm(null, null), order);
        Assert.Null(order.ExternalManagerName);
        Assert.Null(order.ExternalManagerParty);
        Assert.True(new StudyStartOrderFormValidator().Validate(OrderForm(null, null)).IsValid);
    }

    [Fact]
    public void Name_and_party_are_trimmed_and_mapped_to_the_dto()
    {
        var order = new StudyStartOrder();
        StudyStartOrderSupport.Apply(OrderForm("  م. سامر  ", " شركة الاستشارات "), order);
        Assert.Equal("م. سامر", order.ExternalManagerName);
        Assert.Equal("شركة الاستشارات", order.ExternalManagerParty);

        var dto = _mapper.Map<StudyStartOrderDto>(order);
        Assert.Equal("م. سامر", dto.ExternalManagerName);
        Assert.Equal("شركة الاستشارات", dto.ExternalManagerParty);

        var project = _mapper.Map<StudyProjectDto>(new StudyProject { ExternalManagerName = "س", ExternalManagerParty = "ج" });
        Assert.Equal(("س", "ج"), (project.ExternalManagerName, project.ExternalManagerParty));
    }

    [Theory]
    [InlineData(null, "جهة")]
    [InlineData("   ", "جهة")]
    public void A_party_without_a_name_is_dropped(string? name, string party)
    {
        var order = new StudyStartOrder();
        StudyStartOrderSupport.Apply(OrderForm(name, party), order);
        Assert.Null(order.ExternalManagerName);
        Assert.Null(order.ExternalManagerParty);
        Assert.Equal((null, null), StudyRules.ExternalManager(name, party));
    }

    [Fact]
    public void Fields_longer_than_200_characters_are_refused_with_arabic_messages()
    {
        var tooLong = new string('أ', 201);
        var okWithSpaces = "  " + new string('أ', 200) + "  ";

        var order = new StudyStartOrderFormValidator().Validate(OrderForm(tooLong, tooLong));
        Assert.Contains(order.Errors, e => e.ErrorMessage == "اسم مدير المشروع الخارجي لا يتجاوز 200 حرف");
        Assert.Contains(order.Errors, e => e.ErrorMessage == "جهة مدير المشروع الخارجي لا تتجاوز 200 حرف");
        Assert.True(new StudyStartOrderFormValidator().Validate(OrderForm(okWithSpaces, okWithSpaces)).IsValid);

        var project = new StudyProjectFormValidator().Validate(ProjectForm(tooLong, null));
        Assert.Equal(["اسم مدير المشروع الخارجي لا يتجاوز 200 حرف"], project.Errors.Select(e => e.ErrorMessage));
        Assert.True(new StudyProjectFormValidator().Validate(ProjectForm(okWithSpaces, okWithSpaces)).IsValid);
    }

    [Fact]
    public void The_activity_log_line_names_the_new_external_manager_or_its_removal()
    {
        Assert.Null(StudyRules.ExternalManagerChange("س", "ج", "س", "ج"));
        Assert.Null(StudyRules.ExternalManagerChange(null, null, null, null));
        Assert.Equal("مدير المشروع الخارجي: س (ج)", StudyRules.ExternalManagerChange(null, null, "س", "ج"));
        Assert.Equal("مدير المشروع الخارجي: س", StudyRules.ExternalManagerChange("س", "ج", "س", null));
        Assert.Equal("أُزيل مدير المشروع الخارجي", StudyRules.ExternalManagerChange("س", "ج", null, null));
    }

    [Fact]
    public void Matching_the_external_name_gives_no_full_view()
    {
        var user = new User { Id = 7, BranchId = 1, FullName = "م. سامر", Email = "x@example.invalid", PasswordHash = "x", RoleId = 1 };
        var viewer = new Viewer(user, new HashSet<string> { "ViewStudyProjects" });
        var project = new StudyProject { ManagerUserId = 3, ExternalManagerName = "م. سامر" };

        Assert.False(ProjectScope.For(viewer, project).IsFull);
        Assert.True(ProjectScope.For(viewer, new StudyProject { ManagerUserId = 7 }).IsFull);
    }
}

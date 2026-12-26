using API.Filters;
using Application.Common;
using Application.DTOs.Request.CentralStudies;
using Application.Features.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>طلب الواجهة 2026-12-20: لا تاريخ قبل 2024/12/08 في أي مكان، وأسماء أولويات التكليف كلها سرية.</summary>
public class MinimumDateTests
{
    [Fact]
    public void The_earliest_date_is_2024_12_08_and_an_empty_date_is_not_checked()
    {
        Assert.True(DateRules.IsTooEarly(new DateTime(2024, 12, 7, 23, 0, 0)));
        Assert.False(DateRules.IsTooEarly(new DateTime(2024, 12, 8)));
        Assert.False(DateRules.IsTooEarly(default(DateTime)));
        Assert.True(DateRules.IsTooEarly(new DateOnly(2024, 1, 1)));
        Assert.Contains("2024/12/08", DateRules.TooEarly());
    }

    [Fact]
    public void The_filter_rejects_an_old_date_in_a_query_or_inside_a_body()
    {
        Assert.Null(Run(new() { ["from"] = new DateTime(2025, 1, 1), ["dto"] = new StudyEndDateFormDto { EndDate = new DateTime(2026, 1, 1) } }));

        var query = Run(new() { ["from"] = (DateTime?)new DateTime(2024, 6, 1) });
        Assert.NotNull(query);

        var body = Run(new() { ["dto"] = new StudyStartOrderFormDto { OrderDate = new DateTime(2023, 3, 1), StudyStartDate = new DateTime(2026, 1, 1) } });
        Assert.NotNull(body);
        Assert.Contains("dto.orderDate", System.Text.Json.JsonSerializer.Serialize(body!.Value));

        Assert.Null(Run(new() { ["text"] = "2020-01-01", ["id"] = 5 }));   // النص يفحصه مكانه
    }

    [Fact]
    public void Every_assignment_priority_is_secret()
    {
        Assert.Equal("عاجل جداً وسري", StudyRules.Name(StudyPriority.TopSecretUrgent));
        Assert.Equal("عاجل وسري", StudyRules.Name(StudyPriority.Urgent));
        Assert.Equal("عادي وسري", StudyRules.Name(StudyPriority.Normal));
    }

    private static BadRequestObjectResult? Run(Dictionary<string, object?> arguments)
    {
        var action = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
        var context = new ActionExecutingContext(action, [], arguments, controller: new object());
        new MinimumDateFilter().OnActionExecuting(context);
        return context.Result as BadRequestObjectResult;
    }
}

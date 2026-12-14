using Application.Interfaces.Common;
using Domain.Entities.CentralStudiesBranch;
using Domain.Entities.Identity;
using Domain.Entities.Notifications;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace StudyBeneficiaries.Tests;

/// <summary>البث اللحظي «تغيّرت البيانات»: مجال لكل كيان، ومفاتيح السجل وأسلافه في مجاله، والبث مرة واحدة بعد الطلب</summary>
public class DataChangeBroadcastTests
{
    private sealed class CapturingPublisher : IDataChangePublisher
    {
        public List<DataChange> Sent { get; } = [];
        public Task PublishAsync(DataChange change) { Sent.Add(change); return Task.CompletedTask; }
    }

    private static DbContextOptions<DataContext> Options(string name) =>
        new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(name).Options;

    [Fact]
    public void Every_entity_has_a_topic_or_is_ignored_on_purpose()
    {
        using var db = new DataContext(Options(Guid.NewGuid().ToString()));
        var missing = db.Model.GetEntityTypes()
            .Where(t => !t.IsOwned() && !t.HasSharedClrType)
            .Select(t => t.ClrType).Distinct()
            .Where(t => DataChangeTopics.Of(t) == null && !DataChangeTopics.IsIgnored(t))
            .Select(t => t.Name).ToList();
        // كيان جديد بلا مجال لا تُحدَّث صفحاته لحظياً: أضِف قاعدته في DataChangeTopics.Of (والمجال في LiveTopic بالواجهة إن كان جديداً)
        Assert.Empty(missing);
    }

    [Fact]
    public async Task A_task_change_carries_its_stage_and_project_keys_even_when_they_are_not_loaded()
    {
        var name = Guid.NewGuid().ToString();
        await using (var seed = new DataContext(Options(name)))
        {
            seed.StudyProjects.Add(new StudyProject
            {
                Id = 7,
                BranchId = 1,
                Code = "P-7",
                Stages = [new ProjectStage { Id = 5, Name = "التصميم", Tasks = [new StageTask { Id = 9, Title = "مهمة" }] }]
            });
            await seed.SaveChangesAsync();
        }

        var publisher = new CapturingPublisher();
        var collector = new DataChangeCollector(publisher);
        await using (var db = new DataContext(Options(name), collector))
        {
            var task = await db.StageTasks.SingleAsync(t => t.Id == 9);   // المرحلة والمشروع غير محمّلين
            task.Progress = 50;
            await db.SaveChangesAsync();

            db.StageTasks.Add(new StageTask { StageId = 5, Title = "جديدة" });
            await db.SaveChangesAsync();
        }
        Assert.Empty(publisher.Sent);                 // لا بث قبل نهاية الطلب
        await collector.DisposeAsync();

        var change = Assert.Single(publisher.Sent);   // حفظان في الطلب = بث واحد
        Assert.Equal([DataChangeTopics.Studies], change.Topics);
        Assert.NotNull(change.Keys);
        Assert.Contains("StageTask:9", change.Keys);
        Assert.Contains("ProjectStage:5", change.Keys);
        Assert.Contains("StudyProject:7", change.Keys);
        // المضافة: رقمها الحقيقي بعد الحفظ لا الرقم المؤقت
        Assert.Contains(change.Keys, k => k.StartsWith("StageTask:") && k != "StageTask:9" && !k.Contains('-'));
        Assert.DoesNotContain(change.Keys, k => k.StartsWith("User:"));
    }

    [Fact]
    public async Task Login_counters_and_notifications_are_not_broadcast()
    {
        var name = Guid.NewGuid().ToString();
        await using (var seed = new DataContext(Options(name)))
        {
            seed.Users.Add(new User { Id = 1, FullName = "موظف", Email = "a@b.c", PasswordHash = "x", RoleId = 1 });
            await seed.SaveChangesAsync();
        }

        var publisher = new CapturingPublisher();
        var collector = new DataChangeCollector(publisher);
        await using (var db = new DataContext(Options(name), collector))
        {
            var user = await db.Users.SingleAsync();
            user.FailedLoginCount = 3;
            db.Notifications.Add(new Notification { UserId = 1, Title = "t", Message = "m" });
            await db.SaveChangesAsync();
        }
        await collector.DisposeAsync();
        Assert.Empty(publisher.Sent);
    }
}

using Xunit;

namespace StudyBeneficiaries.Tests.EngineeringSupervision;

/// <summary>منصة واحدة مملوءة لكل التقارير: قراءة فقط، فلا تُملأ لكل تقرير من جديد</summary>
public sealed class FilledReports : IAsyncLifetime
{
    /// <summary>كل صلاحيات الإشراف، بلا فرع ولا نظرة مؤسسة</summary>
    public const int Unplaced = 95;

    internal SupervisionWorld World { get; } = new();

    public async Task InitializeAsync()
    {
        await World.FillForReports();
        World.AddUser(Unplaced, null, "بلا فرع", SupervisionWorld.AllSupervision);
    }

    public Task DisposeAsync()
    {
        World.Dispose();
        return Task.CompletedTask;
    }
}

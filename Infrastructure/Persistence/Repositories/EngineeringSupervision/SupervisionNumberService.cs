using Application.Interfaces.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    /// <summary>
    /// عدّاد الترقيم كعدّاد الدراسات (StudyNumberService): UPDATE بقفل السطر (UPDLOCK, HOLDLOCK) داخل معاملة، وإن لم يوجد سطر
    /// للسنة يُنشأ — فطلبان في اللحظة نفسها لا يأخذان الرقم نفسه.
    /// </summary>
    public class SupervisionNumberService : ISupervisionNumberService
    {
        private const string Sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            BEGIN TRAN;
            DECLARE @n int;
            UPDATE [SupervisionNumberSequences] WITH (UPDLOCK, HOLDLOCK)
               SET @n = [LastNumber] = [LastNumber] + 1
             WHERE [DocumentKind] = @kind AND [Year] = @year;
            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO [SupervisionNumberSequences] ([DocumentKind], [Year], [LastNumber]) VALUES (@kind, @year, 1);
                SET @n = 1;
            END
            COMMIT;
            SELECT @n AS [Value];
            """;

        private readonly DataContext _context;

        public SupervisionNumberService(DataContext context) => _context = context;

        public async Task<int> NextAsync(SupervisionDocumentKind kind, int year) =>
            (await _context.Database
                .SqlQueryRaw<int>(Sql, new SqlParameter("@kind", (int)kind), new SqlParameter("@year", year))
                .ToListAsync())
            .Single();
    }
}

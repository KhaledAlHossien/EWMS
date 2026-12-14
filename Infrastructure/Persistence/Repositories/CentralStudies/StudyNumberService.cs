using Application.Interfaces.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    /// <summary>
    /// عدّاد الترقيم: UPDATE بقفل السطر (UPDLOCK, HOLDLOCK) داخل معاملة، وإن لم يوجد سطر للسنة يُنشأ —
    /// فطلبان في اللحظة نفسها لا يأخذان الرقم نفسه.
    /// </summary>
    public class StudyNumberService : IStudyNumberService
    {
        private const string Sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            BEGIN TRAN;
            DECLARE @n int;
            UPDATE [StudyNumberSequences] WITH (UPDLOCK, HOLDLOCK)
               SET @n = [LastNumber] = [LastNumber] + 1
             WHERE [DocumentType] = @type AND [Year] = @year;
            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO [StudyNumberSequences] ([DocumentType], [Year], [LastNumber]) VALUES (@type, @year, 1);
                SET @n = 1;
            END
            COMMIT;
            SELECT @n AS [Value];
            """;

        private readonly DataContext _context;

        public StudyNumberService(DataContext context)
        {
            _context = context;
        }

        public async Task<int> NextAsync(StudyDocumentType type, int year)
        {
            var result = await _context.Database
                .SqlQueryRaw<int>(Sql,
                    new Microsoft.Data.SqlClient.SqlParameter("@type", (int)type),
                    new Microsoft.Data.SqlClient.SqlParameter("@year", year))
                .ToListAsync();
            return result.Single();
        }
    }
}

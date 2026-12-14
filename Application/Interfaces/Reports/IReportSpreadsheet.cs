namespace Application.Interfaces.Reports
{
    public interface IReportSpreadsheet
    {
        byte[] Build(ReportSheet sheet);
    }
}

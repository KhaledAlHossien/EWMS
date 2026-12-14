namespace Application.Interfaces.Common
{
    /// <summary>مجلدات المرفقات داخل المخزن (الجزء الأول من المفتاح)</summary>
    public static class FileAreas
    {
        public const string Vacations = "vacations";
        public const string Tasks = "tasks";
        public const string MapFiles = "map-files";
        public const string Studies = "studies";

        public static readonly string[] All = [Vacations, Tasks, MapFiles, Studies];
    }
}

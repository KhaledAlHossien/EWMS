namespace Application.Interfaces.Common
{
    /// <summary>مجلدات المرفقات داخل المخزن (الجزء الأول من المفتاح)</summary>
    public static class FileAreas
    {
        public const string Vacations = "vacations";
        public const string Tasks = "tasks";
        public const string MapFiles = "map-files";
        public const string Studies = "studies";
        /// <summary>مرفقات الإشراف الهندسي: supervision/projects/{id} (المشروع وعقوده وكفالاته) وsupervision/contractors/{id}</summary>
        public const string Supervision = "supervision";

        public static readonly string[] All = [Vacations, Tasks, MapFiles, Studies, Supervision];
    }
}

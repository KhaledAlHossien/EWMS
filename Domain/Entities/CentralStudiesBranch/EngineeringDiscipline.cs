namespace Domain.Entities.CentralStudiesBranch
{
    /// <summary>اختصاص هندسي: مدني، معماري، ديكور، كهرباء، ميكانيك…</summary>
    public class EngineeringDiscipline
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}

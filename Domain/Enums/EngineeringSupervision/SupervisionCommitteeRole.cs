namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>صفة عضو اللجنة. 3 و4 للجنتي فض العروض وحدهما</summary>
    public enum SupervisionCommitteeRole
    {
        Chairman = 1,   // رئيس اللجنة
        Member = 2,         // عضو
        Organizer = 3,      // منظم الجلسات وعضو مراقب: لا يصوّت ولا يوقّع المحضر
        Complementary = 4   // عضو متمم يُضاف إلى جلسة بعينها ويوقّع محضرها
    }
}

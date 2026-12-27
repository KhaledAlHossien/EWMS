namespace Domain.Enums.EngineeringSupervision
{
    /// <summary>صفة عضو اللجنة. القيمتان 3 «منظم ومراقب» و4 «عضو متمم» محجوزتان للجنتي فض العروض (المرحلة 4)</summary>
    public enum SupervisionCommitteeRole
    {
        Chairman = 1,   // رئيس اللجنة
        Member = 2      // عضو
    }
}

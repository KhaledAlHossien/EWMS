using Domain.Enums.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>العقد وما تقوله وثائقه عن تنفيذه (تُحسب منه متابعة العقد ومتابعة مشروعه)</summary>
    public sealed class SupervisionContractFollowUpRow
    {
        public int ContractId { get; init; }
        public int ProjectId { get; init; }
        public SupervisionContractStatus Status { get; init; }
        public SupervisionCurrency Currency { get; init; }
        public decimal? UsdToSypRate { get; init; }
        /// <summary>القيمة والمدة بعد أوامر التغيير المعتمدة</summary>
        public decimal Value { get; init; }
        public DateTime? CommencementDate { get; init; }
        public int DurationDays { get; init; }
        public DateTime? ActualEndDate { get; init; }

        /// <summary>آخر محضر حصر مؤرشف حُسبت نسبته من بنوده</summary>
        public SupervisionProgressPoint? Measured { get; init; }
        /// <summary>آخر نسبة مكتوبة في محضر حصر مؤرشف</summary>
        public SupervisionProgressPoint? Written { get; init; }
        /// <summary>آخر نسبة قدّرتها زيارة</summary>
        public SupervisionProgressPoint? Visited { get; init; }

        public DateTime? LastVisitAt { get; init; }
        /// <summary>موعد الزيارة التالية كما كتبته آخر زيارة</summary>
        public DateTime? NextVisitDate { get; init; }
        /// <summary>أقرب زيارة مسجّلة لم يحن موعدها</summary>
        public DateTime? PlannedVisitAt { get; init; }
        public int VisitsAwaitingResults { get; init; }

        public int OpenFindings { get; init; }
        public int OverdueFindings { get; init; }
        public int UrgentFindings { get; init; }
    }
}

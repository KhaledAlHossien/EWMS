using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Contracts
{
    /// <summary>
    /// موعد الخطوة التي يقف عندها العقد (توقيع، تصديق، أمر مباشرة، بدء المقاول)، ومتى يُنبَّه به: مرة واحدة قبله بثلاثة أيام، وما بعد فواته
    /// تُظهره لوحة التعاقد. توقيع عقد الترسية موعده مهلة الفائز، وتنبيهه مع عمليته (SupervisionAlerts.Tenders).
    /// </summary>
    public static class SupervisionContractStepRules
    {
        public const int NoticeDays = 3;

        /// <summary>آخر يوم في المهلة. من تاريخي الورقة لا من يوم تسجيلهما، كما تعدّ اللوحة</summary>
        public static DateTime Deadline(SupervisionContractStepRow contract, SupervisionSettings settings) => contract.Status switch
        {
            SupervisionContractStatus.AwaitingCertification => (contract.ContractDate ?? contract.StatusSince).Date.AddDays(settings.StepTargetDays),
            SupervisionContractStatus.AwaitingCommencement => (contract.CertifiedDate ?? contract.StatusSince).Date.AddDays(settings.StepTargetDays),
            SupervisionContractStatus.Running => StartDeadline(contract.CommencementDate ?? contract.StatusSince, settings),
            _ => contract.StatusSince.Date.AddDays(settings.StepTargetDays)
        };

        public static DateTime StartDeadline(DateTime commencement, SupervisionSettings settings) => commencement.Date.AddDays(settings.ContractorStartDays);

        /// <summary>لا يُنبَّه في اليوم الذي بدأت فيه الخطوة: من سجّل ما قبلها يعرف أنها حلّت</summary>
        public static bool IsNoticeDue(DateTime deadline, DateTime statusSince, DateTime now) =>
            now.Date >= deadline.AddDays(-NoticeDays) && now.Date > statusSince.Date;

        /// <summary>«بقي 3 أيام» أو «ينتهي اليوم» أو «مضى منذ يومين»</summary>
        public static string Left(DateTime deadline, DateTime now) => (deadline.Date - now.Date).Days switch
        {
            > 0 and var left => $"بقي {SupervisionRules.DaysText(left)}",
            0 => "تنتهي اليوم",
            var left => $"مضت منذ {SupervisionRules.DaysText(-left)}"
        };

        public static string StartProblem(DateTime commencement) =>
            $"بوشر في {commencement:yyyy/MM/dd} ولم يظهر بدء المقاول بالعمل: لا أعمال جارية في زيارة، ولا محضر حصر";
    }
}

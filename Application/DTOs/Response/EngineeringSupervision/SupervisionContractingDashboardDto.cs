namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>لوحة رئيس قسم التعاقد كما هي الآن: أين العمليات، وما تعثر منها وعند من، والمواعيد القادمة، والتأمينات المحجوزة</summary>
    public class SupervisionContractingDashboardDto
    {
        /// <summary>فارغ = كل الفروع (نظرة المؤسسة)</summary>
        public int? BranchId { get; set; }
        public string? BranchName { get; set; }
        public DateTime AsOf { get; set; }
        /// <summary>كم يوماً إلى الأمام تشمل المواعيد والكفالات القريبة</summary>
        public int HorizonDays { get; set; }

        /// <summary>عمليات التعاقد المفتوحة بحالاتها (كل حالة ولو صفر)، بترتيب حدوثها</summary>
        public List<SupervisionStageCountDto> Tenders { get; set; } = [];
        public int TendersTotal { get; set; }
        /// <summary>العقود التي لم تُباشَر بحالاتها</summary>
        public List<SupervisionStageCountDto> Contracts { get; set; } = [];
        public int ContractsTotal { get; set; }

        /// <summary>كل ما ينتظر خطوة، والمتأخر منه عن مهلة الخطوة، وتوزعه</summary>
        public int WaitingTotal { get; set; }
        public int LateTotal { get; set; }
        public List<SupervisionWaitingStepDto> WaitingSteps { get; set; } = [];
        /// <summary>أقدم المتعثر (عشرة على الأكثر)؛ وكلها في SupervisionDashboards/Waiting</summary>
        public List<SupervisionWaitingDto> Stalled { get; set; } = [];

        /// <summary>ما فات ولم يُعالج (الأقدم أولاً، 50 على الأكثر)، ثم ما يحين ضمن المدة (الأقرب أولاً، 50 على الأكثر)</summary>
        public List<SupervisionDeadlineDto> Deadlines { get; set; } = [];
        public int DeadlinesTotal { get; set; }
        public int OverdueDeadlines { get; set; }

        /// <summary>عقود قائمة اقتربت من حد أوامر التغيير أو تجاوزته (الأقرب إليه أولاً، 50 على الأكثر)</summary>
        public List<SupervisionContractLimitDto> ChangeLimits { get; set; } = [];
        public int ChangeLimitsTotal { get; set; }

        /// <summary>سطر لكل نوع وعملة</summary>
        public List<SupervisionGuaranteeSummaryDto> Guarantees { get; set; } = [];
    }
}

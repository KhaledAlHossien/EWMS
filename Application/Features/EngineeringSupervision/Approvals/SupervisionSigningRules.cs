using Application.Common;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Approvals
{
    /// <summary>
    /// التوقيع الإلكتروني لوثائق الإدارة: من يوقّع كل نوع وبأي ترتيب كما في نماذجهم. المنصب يوقّعه من يملك صلاحيته في الفرع،
    /// والعضو يوقّع سطره وحده. نوع بلا خطوات = ورقة تُؤرشف بصورتها.
    /// </summary>
    public static class SupervisionSigningRules
    {
        public const string Chairman = "رئيس اللجنة";
        public const string Member = "عضو اللجنة";
        public const string Complementary = "عضو متمم";

        private static readonly SupervisionSigningStep Committee = new(true, []);

        /// <summary>بترتيب محضر الاستلام المؤقت PC_01_02، وتُوقَّع بأي ترتيب</summary>
        private static readonly SupervisionSigningStep Clearances = new(false,
        [
            SupervisionSignerRole.QualityControl, SupervisionSignerRole.SurveyAndQuantities, SupervisionSignerRole.PricingAndStandards, SupervisionSignerRole.Warehouses,
            SupervisionSignerRole.Finance, SupervisionSignerRole.Contracts, SupervisionSignerRole.ProjectManagement
        ], IsClearance: true);

        private static readonly SupervisionSigningStep BranchHead = Position(SupervisionSignerRole.BranchHead);

        private static readonly Dictionary<SupervisionDocumentKind, IReadOnlyList<SupervisionSigningStep>> Steps = new()
        {
            [SupervisionDocumentKind.ProvisionalCommittee] = [BranchHead],
            [SupervisionDocumentKind.QualityReport] = [Committee, BranchHead],
            [SupervisionDocumentKind.QuantitySurvey] = [Committee, Position(SupervisionSignerRole.SurveyAndQuantities), BranchHead],
            [SupervisionDocumentKind.PriceMatch] = [Position(SupervisionSignerRole.PricingAndStandards), BranchHead],
            [SupervisionDocumentKind.MaterialMatch] = [Position(SupervisionSignerRole.PricingAndStandards), BranchHead],
            [SupervisionDocumentKind.ProvisionalAcceptance] = [Committee, Clearances, BranchHead],
            [SupervisionDocumentKind.InvestmentHandover] = [BranchHead],
            [SupervisionDocumentKind.FinalCommittee] = [BranchHead],
            // لا خانة لرئيس الفرع في PC_06_02
            [SupervisionDocumentKind.FinalAcceptance] = [Committee],
            // نماذجها لم تصل: كما يُوقَّع كتاب الغرامة
            [SupervisionDocumentKind.ChangeOrder] = [Position(SupervisionSignerRole.Contracts), BranchHead],
            [SupervisionDocumentKind.ContractAnnex] = [Position(SupervisionSignerRole.Contracts), BranchHead],
            [SupervisionDocumentKind.ContractorWarning] = [Position(SupervisionSignerRole.Contracts), BranchHead],
            [SupervisionDocumentKind.PenaltyLetter] = [Position(SupervisionSignerRole.Contracts), BranchHead],
            [SupervisionDocumentKind.ContractorEvaluation] = [BranchHead],
            // التعاقد: كما في «تقرير الفض» و«كتاب اعتماد عقد مقاول» و«إخطار بالترسية» وقراري تشكيل اللجنتين
            [SupervisionDocumentKind.TechnicalOpeningCommittee] = [BranchHead],
            [SupervisionDocumentKind.FinancialOpeningCommittee] = [BranchHead],
            [SupervisionDocumentKind.TenderSession] = [Committee, Position(SupervisionSignerRole.Contracts), BranchHead],
            [SupervisionDocumentKind.TenderAward] = [Committee, Position(SupervisionSignerRole.Contracts), BranchHead],
            [SupervisionDocumentKind.AwardNotice] = [Position(SupervisionSignerRole.Contracts), BranchHead]
        };

        public static readonly SupervisionDocumentKind[] ElectronicKinds = [.. Steps.Keys];

        private static SupervisionSigningStep Position(SupervisionSignerRole role) => new(false, [role]);

        public static IReadOnlyList<SupervisionSigningStep> StepsOf(SupervisionDocumentKind kind) => Steps.GetValueOrDefault(kind) ?? [];

        public static bool IsElectronic(SupervisionDocumentKind kind) => Steps.ContainsKey(kind);

        /// <summary>يوقّعها أعضاء لجنة: من كُتبوا عليها، أو من سمّاهم قرار التشكيل في محضري الاستلام</summary>
        public static bool SignedByMembers(SupervisionDocumentKind kind) => StepsOf(kind).Any(s => s.Members);

        /// <summary>
        /// أعضاء لجنة الوثيقة الذين يوقّعونها، بترتيبهم: من قرار تشكيلها لمحضر الاستلام ومحضر الفض (ومعهم المتممون في الجلسة)
        /// ولكتاب الترسية لجنة جلسته، ولغيرها من كُتبوا عليها. منظم الجلسات مراقب لا يوقّع.
        /// </summary>
        public static List<SupervisionCommitteeMember> MembersOf(SupervisionDocument document)
        {
            var session = document.Session ?? document.Award?.Session;
            var members = session != null ? InOrder(session.CommitteeDocument.Members).Concat(InOrder(session.Document.Members))
                : InOrder(document.Acceptance?.CommitteeDocument.Members ?? document.Members);
            return members.Where(m => m.Role != SupervisionCommitteeRole.Organizer).ToList();
        }

        private static IEnumerable<SupervisionCommitteeMember> InOrder(IEnumerable<SupervisionCommitteeMember> members) =>
            members.OrderBy(m => m.SortOrder).ThenBy(m => m.Id);

        private static string TitleOf(SupervisionCommitteeRole role) => role switch
        {
            SupervisionCommitteeRole.Chairman => Chairman,
            SupervisionCommitteeRole.Complementary => Complementary,
            _ => Member
        };

        public static string PermissionOf(SupervisionSignerRole role) => role switch
        {
            SupervisionSignerRole.BranchHead => SupervisionPermissions.SignAsBranchHead,
            SupervisionSignerRole.ProjectManagement => SupervisionPermissions.SignAsProjectManagement,
            SupervisionSignerRole.QualityControl => SupervisionPermissions.SignAsQualityControl,
            SupervisionSignerRole.SurveyAndQuantities => SupervisionPermissions.SignAsSurvey,
            SupervisionSignerRole.PricingAndStandards => SupervisionPermissions.SignAsPricing,
            SupervisionSignerRole.Warehouses => SupervisionPermissions.SignAsWarehouses,
            SupervisionSignerRole.Finance => SupervisionPermissions.SignAsFinance,
            SupervisionSignerRole.Contracts => SupervisionPermissions.SignAsContracts,
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

        /// <summary>المناصب التي يوقّع بها</summary>
        public static List<SupervisionSignerRole> RolesOf(Viewer viewer) =>
            Enum.GetValues<SupervisionSignerRole>().Where(r => viewer.Has(PermissionOf(r))).ToList();

        // ════════════════════ السطور ════════════════════

        /// <summary>سطر لكل عضو يوقّع في النظام ولكل منصب، ورقم خطوته في SortOrder. خطوة لم يبقَ فيها أحد (كل أعضائها على الورق) تُطوى</summary>
        public static List<SupervisionApproval> RowsFor(SupervisionDocumentKind kind, IReadOnlyList<SupervisionCommitteeMember> signing)
        {
            List<SupervisionApproval> rows = [];
            var number = 0;
            foreach (var step in StepsOf(kind))
            {
                if (step.Members && signing.Count == 0) continue;
                number++;
                rows.AddRange(step.Members
                    ? signing.Select(m => new SupervisionApproval
                    {
                        Kind = SupervisionApprovalKind.Membership,
                        SortOrder = number,
                        UserId = m.UserId,
                        Title = TitleOf(m.Role),
                        Decision = SupervisionApprovalDecision.Pending
                    })
                    : step.Roles.Select(role => new SupervisionApproval
                    {
                        Kind = SupervisionApprovalKind.Position,
                        SortOrder = number,
                        Role = role,
                        Decision = SupervisionApprovalDecision.Pending
                    }));
            }
            return rows;
        }

        public static bool IsSignature(SupervisionApproval row) => row.Kind != SupervisionApprovalKind.PaperName;

        /// <summary>مخالصة قسم في محضر الاستلام المؤقت (وحدها تقبل حسماً)</summary>
        public static bool IsClearance(SupervisionDocumentKind kind, SupervisionSignerRole? role) =>
            role is { } r && StepsOf(kind).Any(s => s.IsClearance && s.Roles.Contains(r));

        /// <summary>الخطوة التي جاء دورها: أدناها وفيها توقيع ينتظر (null = اكتملت)</summary>
        public static int? CurrentStep(IEnumerable<SupervisionApproval> rows) =>
            rows.Where(r => r.Decision == SupervisionApprovalDecision.Pending).Min(r => (int?)r.SortOrder);

        /// <summary>هذا السطر سطره: العضو نفسه وله توقيع محاضر اللجان، أو من يملك صلاحية المنصب</summary>
        public static bool IsSignerOf(SupervisionApprovalKind kind, SupervisionSignerRole? role, int? userId, Viewer viewer) => kind switch
        {
            SupervisionApprovalKind.Membership => userId == viewer.Id && viewer.Has(SupervisionPermissions.SignAsMember),
            SupervisionApprovalKind.Position => role is { } r && viewer.Has(PermissionOf(r)),
            _ => false
        };

        /// <summary>
        /// ينتظر توقيعه عليها أو وقّعها (من وقّع يبقى يراها ولو نُقل من منصبه)، أو عضو في اللجنة المكتوبة عليها وله توقيع محاضر اللجان
        /// </summary>
        public static bool IsSigner(SupervisionDocument document, Viewer viewer) =>
            document.Approvals.Where(IsSignature).Any(r => r.UserId == viewer.Id || IsSignerOf(r.Kind, r.Role, r.UserId, viewer))
            || (viewer.Has(SupervisionPermissions.SignAsMember) && document.Members.Any(m => m.UserId == viewer.Id));

        /// <summary>«رئيس الفرع»، «العقود»، «عضو اللجنة»: صفته في العرض والإشعارات والسجل</summary>
        public static string Capacity(SupervisionApprovalKind kind, SupervisionSignerRole? role, string? title) =>
            kind == SupervisionApprovalKind.Position && role is { } r ? SupervisionRules.Name(r) : title ?? Member;

        /// <summary>ترتيب عرض السطور: بخطواتها، والمناصب بترتيب النموذج، ورئيس اللجنة قبل أعضائها</summary>
        public static int DisplayOrder(SupervisionDocumentKind kind, SupervisionSignerRole? role, string? title)
        {
            if (role is not { } r) return title == Chairman ? 0 : 1;
            var roles = StepsOf(kind).FirstOrDefault(s => s.Roles.Contains(r))?.Roles;
            return roles == null ? int.MaxValue : roles.ToList().IndexOf(r);
        }
    }
}

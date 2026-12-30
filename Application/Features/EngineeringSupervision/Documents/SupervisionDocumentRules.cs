using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// قواعد الوثائق: أنواعها وترقيمها وصلاحيات كل نوع وما يلزم نموذجها. دورتها (مرحلة العقد والإرسال والأرشفة والتراجع) في
    /// SupervisionDocumentRules.Lifecycle.cs، وتواقيعها في SupervisionSigningRules.
    /// </summary>
    public static partial class SupervisionDocumentRules
    {
        public const int MaxPeople = 20;
        public const int MaxMembers = 30;
        public const string NoScan = "ارفع صورة الوثيقة الموقّعة أولاً (نوع المرفق «صورة الوثيقة الموقّعة»)";
        public const string SourceMissing = "حدّد مصدر الوثيقة: من الإدارة أو وارد من الفرع التنفيذي";

        /// <summary>أنواع برأسها فقط (وأعضاء لجنتها) تُدار من صفحة الوثائق؛ ولما له تفاصيل صفحته</summary>
        public static bool IsGeneral(SupervisionDocumentKind kind) => IsCommittee(kind) || IsMilestone(kind) || NeedsSummary(kind)
            || kind is SupervisionDocumentKind.SiteReceipt or SupervisionDocumentKind.AwardNotice;

        /// <summary>قرار تشكيل لجنة: رئيس واحد وأعضاء</summary>
        public static bool IsCommittee(SupervisionDocumentKind kind) => IsOpeningCommittee(kind)
            || kind is SupervisionDocumentKind.ExecutionCommittee or SupervisionDocumentKind.ProvisionalCommittee or SupervisionDocumentKind.FinalCommittee;

        /// <summary>لجنة فض العروض، الفنية أو المالية: لكل عمليات الفرع حتى تنتهي مدتها، فلا مشروع لقرارها</summary>
        public static bool IsOpeningCommittee(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.TechnicalOpeningCommittee or SupervisionDocumentKind.FinancialOpeningCommittee;

        /// <summary>تخص عملية تعاقد بعينها (قيد CHECK)</summary>
        public static bool NeedsTender(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.TenderSession or SupervisionDocumentKind.TenderAward or SupervisionDocumentKind.AwardNotice;

        /// <summary>أعضاء يُكتبون عليها: قرارات التشكيل، ولجنتا الجودة والمساحة (لا قرار يشكّلهما في نماذجهم)، والمتممون في جلسة فض</summary>
        public static bool HasMembers(SupervisionDocumentKind kind) =>
            IsCommittee(kind) || kind is SupervisionDocumentKind.QualityReport or SupervisionDocumentKind.QuantitySurvey or SupervisionDocumentKind.TenderSession;

        /// <summary>محضر حصر كميات: المرحلي أو النهائي، والحصر الفعلي للاستلام</summary>
        public static readonly SupervisionDocumentKind[] QuantityKinds = [SupervisionDocumentKind.QuantityReport, SupervisionDocumentKind.QuantitySurvey];

        /// <summary>مطابقة مواد: الدورية، ومطابقة الاستلام</summary>
        public static readonly SupervisionDocumentKind[] MaterialKinds = [SupervisionDocumentKind.MaterialReport, SupervisionDocumentKind.MaterialMatch];

        /// <summary>ورقة أرشيف لا حقول لها: ملخصها هو ما يُبحث به عنها</summary>
        public static bool NeedsSummary(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.AreaBook or SupervisionDocumentKind.DailyReport or SupervisionDocumentKind.MeetingMinutes or SupervisionDocumentKind.OtherPaper;

        /// <summary>ورقة يغيّر تاريخها المؤثر حالة العقد (ومحضرا الاستلام مثلها، وتاريخهما يوم الكشف)</summary>
        public static bool IsMilestone(SupervisionDocumentKind kind) =>
            kind is SupervisionDocumentKind.Commencement or SupervisionDocumentKind.EndOfWorks;

        /// <summary>تخص عقداً بعينه؛ ولجنة التنفيذ واستلام الموقع من المالك وورق الأرشيف قد تخص المشروع كله، ووثائق التعاقد تسبق العقد (قيد CHECK)</summary>
        public static bool NeedsContract(SupervisionDocumentKind kind) =>
            !NeedsSummary(kind) && !IsOpeningCommittee(kind) && !NeedsTender(kind)
            && kind is not (SupervisionDocumentKind.ExecutionCommittee or SupervisionDocumentKind.SiteReceipt);

        /// <summary>أنواع صفحة الوثائق التي تُكتب لعقد أو يصح ربطها به (لا قرارا لجنتي الفض ولا إخطار الترسية)</summary>
        public static readonly SupervisionDocumentKind[] GeneralContractKinds =
            Enum.GetValues<SupervisionDocumentKind>().Where(k => IsGeneral(k) && !IsOpeningCommittee(k) && !NeedsTender(k)).ToArray();

        /// <summary>موقّع ولو انتهى أمره؛ لا ورق ميداني لعقد لم يُوقَّع أو أُلغي قبل المباشرة</summary>
        public static bool IsSigned(SupervisionContractStatus status) =>
            status is not (SupervisionContractStatus.Preparing or SupervisionContractStatus.Cancelled);

        // ════════════════════ الترقيم ════════════════════

        /// <summary>رمز النموذج الورقي (PC_06_01 بحسب تسلسلهم: نموذج قرار اللجنة النهائية لم يصل)</summary>
        public static string? PaperCode(SupervisionDocumentKind kind) => kind switch
        {
            SupervisionDocumentKind.ExecutionCommittee => "P_01",
            SupervisionDocumentKind.SiteReceipt => "P_02_01",
            SupervisionDocumentKind.Commencement => "P_02_02",
            SupervisionDocumentKind.FieldVisit => "P_03",
            SupervisionDocumentKind.QuantityReport => "P_04",
            SupervisionDocumentKind.MaterialReport => "P_05",
            SupervisionDocumentKind.EndOfWorks => "P_06",
            SupervisionDocumentKind.AreaBook => "F_01",
            SupervisionDocumentKind.ProvisionalCommittee => "PC_01_01",
            SupervisionDocumentKind.ProvisionalAcceptance => "PC_01_02",
            SupervisionDocumentKind.QualityReport => "PC_02_02",
            SupervisionDocumentKind.QuantitySurvey => "PC_03_02",
            SupervisionDocumentKind.PriceMatch => "PC_04_01",
            SupervisionDocumentKind.MaterialMatch => "PC_04_02",
            SupervisionDocumentKind.InvestmentHandover => "PC_05",
            SupervisionDocumentKind.FinalCommittee => "PC_06_01",
            SupervisionDocumentKind.FinalAcceptance => "PC_06_02",
            _ => null
        };

        /// <summary>رقم النظام: رمز النموذج بلا شرطات، ثم السنة، ثم التسلسل (P0202-26-0001)</summary>
        public static string Number(SupervisionDocumentKind kind, int year, int number)
        {
            var prefix = PaperCode(kind)?.Replace("_", string.Empty) ?? kind switch
            {
                SupervisionDocumentKind.DailyReport => "DR",
                SupervisionDocumentKind.MeetingMinutes => "MM",
                SupervisionDocumentKind.ChangeOrder => "CO",
                SupervisionDocumentKind.ContractAnnex => "CA",
                SupervisionDocumentKind.ContractorWarning => "CW",
                SupervisionDocumentKind.PenaltyLetter => "PN",
                SupervisionDocumentKind.ContractorEvaluation => "EV",
                SupervisionDocumentKind.TechnicalOpeningCommittee => "TOC",
                SupervisionDocumentKind.FinancialOpeningCommittee => "FOC",
                SupervisionDocumentKind.TenderSession => "TS",
                SupervisionDocumentKind.TenderAward => "TA",
                SupervisionDocumentKind.AwardNotice => "AN",
                _ => "DOC"
            };
            return $"{prefix}-{year % 100:D2}-{number:D4}";
        }

        // ════════════════════ الصلاحيات ════════════════════

        public static SupervisionDocumentPermissions PermissionsOf(SupervisionDocumentKind kind) => kind switch
        {
            SupervisionDocumentKind.FieldVisit => new(SupervisionPermissions.ViewVisits, SupervisionPermissions.CreateVisit,
                SupervisionPermissions.EditVisit, SupervisionPermissions.DeleteVisit),
            SupervisionDocumentKind.QuantityReport or SupervisionDocumentKind.QuantitySurvey => new(SupervisionPermissions.ViewQuantities,
                SupervisionPermissions.CreateQuantityReport, SupervisionPermissions.EditQuantityReport, SupervisionPermissions.DeleteQuantityReport),
            SupervisionDocumentKind.MaterialReport or SupervisionDocumentKind.MaterialMatch => new(SupervisionPermissions.ViewMaterials,
                SupervisionPermissions.CreateMaterialReport, SupervisionPermissions.EditMaterialReport, SupervisionPermissions.DeleteMaterialReport),
            SupervisionDocumentKind.QualityReport => new(SupervisionPermissions.ViewQualityReports, SupervisionPermissions.CreateQualityReport,
                SupervisionPermissions.EditQualityReport, SupervisionPermissions.DeleteQualityReport),
            SupervisionDocumentKind.PriceMatch => new(SupervisionPermissions.ViewPriceMatches, SupervisionPermissions.CreatePriceMatch,
                SupervisionPermissions.EditPriceMatch, SupervisionPermissions.DeletePriceMatch),
            SupervisionDocumentKind.ProvisionalAcceptance or SupervisionDocumentKind.FinalAcceptance or SupervisionDocumentKind.InvestmentHandover => new(
                SupervisionPermissions.ViewAcceptances, SupervisionPermissions.CreateAcceptance, SupervisionPermissions.EditAcceptance, SupervisionPermissions.DeleteAcceptance),
            SupervisionDocumentKind.ChangeOrder or SupervisionDocumentKind.ContractAnnex => new(SupervisionPermissions.ViewChanges,
                SupervisionPermissions.CreateChange, SupervisionPermissions.EditChange, SupervisionPermissions.DeleteChange),
            SupervisionDocumentKind.ContractorWarning => new(SupervisionPermissions.ViewWarnings, SupervisionPermissions.CreateWarning,
                SupervisionPermissions.EditWarning, SupervisionPermissions.DeleteWarning),
            SupervisionDocumentKind.PenaltyLetter => new(SupervisionPermissions.ViewPenalties, SupervisionPermissions.CreatePenalty,
                SupervisionPermissions.EditPenalty, SupervisionPermissions.DeletePenalty),
            SupervisionDocumentKind.ContractorEvaluation => new(SupervisionPermissions.ViewEvaluations, SupervisionPermissions.CreateEvaluation,
                SupervisionPermissions.EditEvaluation, SupervisionPermissions.DeleteEvaluation),
            // محضر الجلسة وكتاب الترسية يراهما من يرى العمليات؛ وقرارا اللجنتين والإخطار من «الوثائق» كبقية القرارات والكتب
            SupervisionDocumentKind.TenderSession => new(SupervisionPermissions.ViewTenders, SupervisionPermissions.CreateTenderSession,
                SupervisionPermissions.EditTenderSession, SupervisionPermissions.DeleteTenderSession),
            SupervisionDocumentKind.TenderAward => new(SupervisionPermissions.ViewTenders, SupervisionPermissions.CreateTenderAward,
                SupervisionPermissions.EditTenderAward, SupervisionPermissions.DeleteTenderAward),
            _ => new(SupervisionPermissions.ViewDocuments, SupervisionPermissions.CreateDocument,
                SupervisionPermissions.EditDocument, SupervisionPermissions.DeleteDocument)
        };

        /// <summary>زيارة اسمه عليها وله إدخال نتائج زياراته: يراها ويُدخل نتائجها ومرفقاتها بلا صلاحيات الزيارات العامة</summary>
        public static bool IsOwnVisit(SupervisionDocumentKind kind, bool isMine, Viewer viewer) =>
            kind == SupervisionDocumentKind.FieldVisit && isMine && viewer.Has(SupervisionPermissions.EnterVisitResults);

        /// <param name="isSigner">من موقّعيها أو من أعضاء لجنتها: يراها ولو لم يملك صلاحية عرض نوعها</param>
        public static bool CanView(SupervisionDocumentKind kind, bool isMine, bool isSigner, Viewer viewer) =>
            viewer.Has(PermissionsOf(kind).View) || IsOwnVisit(kind, isMine, viewer) || isSigner;

        /// <summary>الأنواع التي يراها في قائمة الوثائق</summary>
        public static List<SupervisionDocumentKind> VisibleKinds(Viewer viewer) =>
            Enum.GetValues<SupervisionDocumentKind>().Where(k => viewer.Has(PermissionsOf(k).View)).ToList();

        // ════════════════════ النموذج ════════════════════

        /// <summary>أول ما ينقص نموذج وثيقة عامة حسب نوعها (null = مكتمل)</summary>
        public static string? FormProblem(SupervisionDocumentKind kind, SupervisionDocumentFormDto dto, bool hasContract, DateTime today)
        {
            if (NeedsContract(kind) && !hasContract) return "اختر العقد الذي تخصه الوثيقة";
            // خطأ في كتابة السنة لا يصل إلى مواعيد العقد؛ وما دونه يُقبل ويُنبَّه عليه
            if (dto.EffectiveDate > today.AddYears(1) || dto.SiteHandoverDate > today.AddYears(1)) return "التاريخ المكتوب بعد أكثر من سنة — راجعه";
            if (IsCommittee(kind))
                return IsOpeningCommittee(kind) && dto.ValidUntil?.Date < dto.DocumentDate.Date ? "مدة عمل اللجنة لا تنتهي قبل قرار تشكيلها" : MembersProblem(kind, dto.Members);
            switch (kind)
            {
                case SupervisionDocumentKind.AwardNotice when dto.ValidUntil == null:
                    return "حدّد مهلة الفائز لاستكمال التعاقد (التأمين النهائي والوثائق والتوقيع)";
                case SupervisionDocumentKind.AwardNotice when dto.ValidUntil?.Date < dto.DocumentDate.Date:
                    return "مهلة استكمال التعاقد لا تسبق تاريخ الإخطار";
                case SupervisionDocumentKind.SiteReceipt when dto.SiteHandoverDate == null:
                    return "تاريخ استلام الموقع مطلوب";
                case SupervisionDocumentKind.Commencement when dto.EffectiveDate == null:
                    return "تاريخ المباشرة المعتمد مطلوب — منه تبدأ مدة العقد";
                case SupervisionDocumentKind.EndOfWorks when dto.EffectiveDate == null:
                    return "تاريخ انتهاء الأعمال الفعلي مطلوب";
                case SupervisionDocumentKind.EndOfWorks when dto.EffectiveDate?.Date > today:
                    return "تاريخ انتهاء الأعمال لا يكون في المستقبل";
                default:
                    return NeedsSummary(kind) && string.IsNullOrWhiteSpace(dto.Summary) ? "اكتب ملخص الوثيقة — به يُبحث عنها في الأرشيف" : null;
            }
        }

        /// <summary>
        /// لكل لجنة أعضاء ورئيس واحد. منظم الجلسات المراقب في لجنتي الفض وحدهما، ومعه فيهما عضو على الأقل غير الرئيس؛ والمتمم
        /// يُضاف إلى محضر الجلسة وحده (لجنتها في قرار تشكيلها)
        /// </summary>
        public static string? MembersProblem(SupervisionDocumentKind kind, IReadOnlyCollection<SupervisionCommitteeMemberFormDto>? members)
        {
            int Count(SupervisionCommitteeRole role) => members?.Count(m => m.Role == (int)role) ?? 0;
            var complementary = Count(SupervisionCommitteeRole.Complementary);
            if (kind == SupervisionDocumentKind.TenderSession)
                return complementary == (members?.Count ?? 0) ? null : "يُضاف إلى محضر الجلسة أعضاء متممون فقط — رئيس اللجنة وأعضاؤها في قرار تشكيلها";
            if (complementary > 0) return "العضو المتمم يُضاف إلى محضر جلسة فض بعينها";
            if (Count(SupervisionCommitteeRole.Organizer) > (IsOpeningCommittee(kind) ? 1 : 0))
                return IsOpeningCommittee(kind) ? "للجنة منظم جلسات واحد" : "منظم الجلسات المراقب في لجنتي فض العروض فقط";
            return Count(SupervisionCommitteeRole.Chairman) switch
            {
                1 when IsOpeningCommittee(kind) && Count(SupervisionCommitteeRole.Member) == 0 => "أضف إلى رئيس اللجنة عضواً يصوّت معه على الأقل",
                1 => null,
                > 1 => "للجنة رئيس واحد — صحّح أدوار الأعضاء",
                _ => "أضف أعضاء اللجنة وحدّد رئيسها"
            };
        }
    }
}

using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Approvals;
using Application.Features.EngineeringSupervision.Changes;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Features.EngineeringSupervision.Tenders;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Identity;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// ما تتشاركه عمليات الوثائق بكل أنواعها: التحميل بالحدّ وبصلاحية النوع، الرقم، من عليها، السجل، ورأس الـ DTO
    /// بأعلامه وتنبيهاته. تفاصيل كل نوع في مجلده، والتواقيع الإلكترونية في Approvals.
    /// </summary>
    public class SupervisionDocumentSupport
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionNumberService _numbers;
        private readonly IUserService _users;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionApprovalSupport _approvals;
        private readonly SupervisionChangeMeter _changes;
        private readonly SupervisionKit _kit;

        public SupervisionDocumentSupport(ISupervisionDocumentService service, ISupervisionNumberService numbers, IUserService users,
            SupervisionContractSupport contracts, SupervisionApprovalSupport approvals, SupervisionChangeMeter changes, SupervisionKit kit)
        {
            _service = service;
            _numbers = numbers;
            _users = users;
            _contracts = contracts;
            _approvals = approvals;
            _changes = changes;
            _kit = kit;
        }

        // ════════════════════ التحميل ════════════════════

        /// <param name="kinds">أنواع الصفحة التي طلبتها: رقم وثيقة من نوع آخر «غير موجود» فيها (بلا أنواع = أي وثيقة)</param>
        public async Task<SupervisionDocument> LoadAsync(int id, Viewer viewer, params SupervisionDocumentKind[] kinds)
        {
            var document = await _service.GetByIdAsync(id);
            if (document == null || (kinds.Length > 0 && !kinds.Contains(document.Kind))) throw NotFound(kinds);
            SupervisionRules.EnsureInScope(viewer, document.BranchId);
            if (!SupervisionDocumentRules.CanView(document.Kind, IsMine(document, viewer), SupervisionSigningRules.IsSigner(document, viewer), viewer))
                throw new UnauthorizedAccessException("لا تملك صلاحية عرض هذا النوع من الوثائق");
            return document;
        }

        /// <summary>
        /// وثيقة يُعمل عليها: مشروعها مفتوح، وهي مسودة أو مرفوضة. المرفوضة تعود مسودة وتُمحى تواقيعها، ويُحفظ ذلك مع التعديل نفسه.
        /// </summary>
        public async Task<SupervisionDocument> LoadEditableAsync(int id, Viewer viewer, params SupervisionDocumentKind[] kinds)
        {
            var document = await LoadAsync(id, viewer, kinds);
            EnsureOpen(document);
            if (!SupervisionDocumentRules.IsEditable(document.Status))
                throw new InvalidOperationException(document.Status switch
                {
                    SupervisionDocumentStatus.Archived => "الوثيقة مؤرشفة — أعدها إلى مسودة بسبب لتعديلها",
                    SupervisionDocumentStatus.PendingSignatures => "الوثيقة بانتظار التواقيع — أعدها إلى مسودة بسبب لتعديلها",
                    _ => "الوثيقة ملغاة — أعدها إلى مسودة أولاً"
                });
            if (document.Status == SupervisionDocumentStatus.Rejected) ToDraft(document);
            return document;
        }

        /// <summary>مشروعها مفتوح (وقرارا لجنتي الفض لا مشروع لهما)</summary>
        public static void EnsureOpen(SupervisionDocument document)
        {
            if (document.Project is { } project) SupervisionRules.EnsureOpen(project);
        }

        /// <summary>المسودة بلا تواقيع: من وقّع قبلها يبقى في سجل النشاط، وترسل من جديد إلى الجميع</summary>
        public static void ToDraft(SupervisionDocument document)
        {
            document.Status = SupervisionDocumentStatus.Draft;
            document.SubmittedAt = null;
            document.Approvals.RemoveAll(SupervisionSigningRules.IsSignature);
        }

        public static KeyNotFoundException NotFound(params SupervisionDocumentKind[] kinds) => new(kinds.FirstOrDefault() switch
        {
            SupervisionDocumentKind.FieldVisit => "الزيارة غير موجودة",
            SupervisionDocumentKind.QuantityReport => "محضر الحصر غير موجود",
            SupervisionDocumentKind.MaterialReport => "تقرير مطابقة المواد غير موجود",
            SupervisionDocumentKind.QualityReport => "تقرير لجنة الجودة غير موجود",
            SupervisionDocumentKind.PriceMatch => "مطابقة الكشوف غير موجودة",
            SupervisionDocumentKind.ChangeOrder => "أمر التغيير غير موجود",
            SupervisionDocumentKind.ContractAnnex => "ملحق العقد غير موجود",
            SupervisionDocumentKind.ContractorWarning => "الإنذار غير موجود",
            SupervisionDocumentKind.ProvisionalAcceptance => "محضر الاستلام غير موجود",
            SupervisionDocumentKind.InvestmentHandover => "محضر التسليم للاستثمار غير موجود",
            SupervisionDocumentKind.PenaltyLetter => "كتاب الغرامة غير موجود",
            SupervisionDocumentKind.ContractorEvaluation => "بطاقة التقييم غير موجودة",
            SupervisionDocumentKind.TenderSession => "محضر الجلسة غير موجود",
            SupervisionDocumentKind.TenderAward => "كتاب الترسية غير موجود",
            _ => "الوثيقة غير موجودة"
        });

        public static bool IsMine(SupervisionDocument document, Viewer viewer) => document.Approvals.Any(a => a.UserId == viewer.Id);

        /// <summary>عقد تُضاف إليه وثيقة من هذا النوع: ضمن الحدّ ومشروعه مفتوح ومرحلته تسمح بها</summary>
        public async Task<SupervisionContract> ContractForAsync(SupervisionDocumentKind kind, int contractId, Viewer viewer)
        {
            var contract = await _contracts.LoadOpenAsync(contractId, viewer);
            EnsureFits(kind, contract);
            return contract;
        }

        public static void EnsureFits(SupervisionDocumentKind kind, SupervisionContract contract)
        {
            if (SupervisionDocumentRules.CreateProblem(kind, contract.Status, contract.CommencementDate, contract.ActualEndDate) is string problem)
                throw new InvalidOperationException(problem);
        }

        /// <summary>الأرشفة والتراجع عنها: صلاحيتهما واحدة لكل الأنواع، ومعها رؤية النوع (فحصها LoadAsync، ومن يُدخل نتائج زيارته وحدها لا يؤرشفها)</summary>
        public static void EnsureCanArchive(SupervisionDocument document, Viewer viewer)
        {
            if (!viewer.Has(SupervisionPermissions.ArchiveDocument) || !viewer.Has(SupervisionDocumentRules.PermissionsOf(document.Kind).View))
                throw new UnauthorizedAccessException("لا تملك صلاحية أرشفة هذا النوع من الوثائق");
        }

        /// <summary>وثيقة بانتظار التواقيع يسحبها من يعدّل نوعها أيضاً؛ والمؤرشفة لمن يؤرشف وحده</summary>
        public static void EnsureCanReturn(SupervisionDocument document, Viewer viewer)
        {
            if (document.Status != SupervisionDocumentStatus.PendingSignatures || !viewer.Has(SupervisionDocumentRules.PermissionsOf(document.Kind).Edit))
                EnsureCanArchive(document, viewer);
        }

        public async Task EnsureNoAttachmentsAsync(SupervisionDocument document)
        {
            if (await _service.HasAttachmentsAsync(document.Id))
                throw new InvalidOperationException("للوثيقة مرفقات — احذفها أولاً");
        }

        /// <summary>
        /// حذف مسودة (أو مرفوضة) بلا مرفقات ولا تقوم عليها وثيقة أخرى ولو مسودة. سطور تفاصيلها تُحمَّل قبل ذلك فتُحذف معها
        /// </summary>
        public async Task DeleteAsync(SupervisionDocument document)
        {
            await EnsureNoAttachmentsAsync(document);
            if (await _service.GetUsingAsync(document.Id) is { Count: > 0 } users)
                throw new InvalidOperationException($"تقوم عليها وثائق أخرى: {string.Join("، ", users.Select(u => $"{SupervisionRules.Name(u.Kind)} {u.Number}"))} — غيّرها أولاً");
            await _service.DeleteAsync(document);
            await LogAsync(document, SupervisionLogAction.Deleted, "حذف");
        }

        // ════════════════════ الإنشاء ════════════════════

        /// <summary>رأس مسودة بلا رقم؛ الرقم يُؤخذ أخيراً (NumberAsync) كي لا يضيع مع نموذج مرفوض</summary>
        public static SupervisionDocument New(SupervisionDocumentKind kind, SupervisionProject project, SupervisionContract? contract, Viewer viewer)
        {
            var document = New(kind, project.BranchId, viewer);
            (document.ProjectId, document.Project) = (project.Id, project);
            (document.ContractId, document.Contract) = (contract?.Id, contract);
            return document;
        }

        /// <summary>وثيقة عملية تعاقد: محضر جلسة أو كتاب ترسية أو إخطارها</summary>
        public static SupervisionDocument New(SupervisionDocumentKind kind, SupervisionTender tender, Viewer viewer)
        {
            var document = New(kind, tender.Project, null, viewer);
            (document.TenderId, document.Tender) = (tender.Id, tender);
            return document;
        }

        /// <summary>وثيقة للفرع بلا مشروع: قرارا لجنتي الفض</summary>
        public static SupervisionDocument New(SupervisionDocumentKind kind, int branchId, Viewer viewer) => new()
        {
            Kind = kind,
            BranchId = branchId,
            Source = SupervisionDocumentSource.Administration,
            Status = SupervisionDocumentStatus.Draft,
            CreatedByUserId = viewer.Id,
            CreatedAt = DateTime.Now
        };

        /// <summary>الرقم التالي لنوعها في سنة تسجيلها (حذف المسودة يترك فراغاً كوثائق الدراسات)</summary>
        public async Task NumberAsync(SupervisionDocument document)
        {
            var year = document.CreatedAt.Year;
            document.Number = SupervisionDocumentRules.Number(document.Kind, year, await _numbers.NextAsync(document.Kind, year));
        }

        /// <summary>رأس وثيقة تُوقَّع في النظام: من الإدارة دائماً، فلا مصدر في نموذجها</summary>
        public static void ApplyHeader(SupervisionDocument document, ISupervisionDocumentHeaderForm dto) =>
            ApplyHeader(document, (int)SupervisionDocumentSource.Administration, dto.PaperNumber, dto.DocumentDate, dto.Summary);

        /// <summary>رأس كل وثيقة: المصدر ورقم الورقة وتاريخها وملخصها</summary>
        public static void ApplyHeader(SupervisionDocument document, int source, string? paperNumber, DateTime date, string? summary)
        {
            if (!SupervisionSigningRules.IsElectronic(document.Kind)) document.Source = (SupervisionDocumentSource)source;
            document.PaperNumber = SupervisionRules.Clean(paperNumber);
            document.DocumentDate = date.Date;
            document.Summary = SupervisionRules.Clean(summary);
        }

        // ════════════════════ من عليها ════════════════════

        /// <summary>يستبدل من على الورقة بترتيبهم؛ null = بلا تغيير. وما يُوقَّع في النظام تواقيعه من خطوات نوعه لا من النموذج</summary>
        public async Task SetPeopleAsync(SupervisionDocument document, IReadOnlyList<SupervisionPersonFormDto>? people)
        {
            if (people == null || SupervisionSigningRules.IsElectronic(document.Kind)) return;
            var known = document.Approvals.Where(a => a.UserId != null).Select(a => a.UserId!.Value).ToHashSet();
            await EnsureEmployeesAsync(people.Select(p => p.UserId), known, document.BranchId);
            document.Approvals.Clear();
            document.Approvals.AddRange(people.Select((p, i) => new SupervisionApproval
            {
                SortOrder = i + 1,
                UserId = p.UserId is > 0 ? p.UserId : null,
                PersonName = p.UserId is > 0 ? null : p.Name!.Trim(),
                Title = SupervisionRules.Clean(p.Title)
            }));
        }

        /// <summary>لجنة بأعضائها ورئيسها؛ null = بلا تغيير (وللجديدة يلزمون، إلا المتممين في جلسة فض)</summary>
        public async Task SetMembersAsync(SupervisionDocument document, IReadOnlyList<SupervisionCommitteeMemberFormDto>? members)
        {
            if (members == null && (document.Members.Count > 0 || document.Kind == SupervisionDocumentKind.TenderSession)) return;
            if (SupervisionDocumentRules.MembersProblem(document.Kind, members) is string problem) throw new InvalidOperationException(problem);
            var known = document.Members.Where(m => m.UserId != null).Select(m => m.UserId!.Value).ToHashSet();
            await EnsureEmployeesAsync(members!.Select(m => m.UserId), known, document.BranchId);
            document.Members.Clear();
            document.Members.AddRange(members!.Select((m, i) => new SupervisionCommitteeMember
            {
                SortOrder = i + 1,
                UserId = m.UserId is > 0 ? m.UserId : null,
                PersonName = m.UserId is > 0 ? null : m.Name!.Trim(),
                Role = (SupervisionCommitteeRole)m.Role,
                JobTitle = SupervisionRules.Clean(m.JobTitle)
            }));
        }

        /// <summary>موظفون نشطون من فرع الإشراف بلا تكرار؛ ومن كان على الوثيقة يبقى ولو عُطّل حسابه أو نُقل</summary>
        private async Task EnsureEmployeesAsync(IEnumerable<int?> userIds, IReadOnlySet<int> known, int branchId)
        {
            HashSet<int> seen = [];
            foreach (var id in userIds.Where(id => id is > 0).Select(id => id!.Value))
            {
                if (!seen.Add(id)) throw new InvalidOperationException("موظف مكرر — يُذكر مرة واحدة على الوثيقة");
                if (!known.Contains(id)) SupervisionRules.EnsureBranchEmployee(await _users.GetByIdAsync(id), branchId, "موظف على الوثيقة");
            }
        }

        // ════════════════════ السجل ════════════════════

        /// <summary>«محضر حصر الكميات P04-26-0003»</summary>
        public static string Label(SupervisionDocument document) => $"{SupervisionRules.Name(document.Kind)} {document.Number}";

        /// <summary>«الكود — اسم المشروع» في الإشعارات، ولقراري لجنتي الفض «تعاقد الفرع»</summary>
        public static string ProjectText(SupervisionDocument document) =>
            document.Project is { } project ? $"{project.Code} — {project.Name}" : "تعاقد الفرع";

        public Task LogAsync(SupervisionDocument document, SupervisionLogAction action, string verb, string? details = null) =>
            _kit.LogAsync(document.BranchId, document.ProjectId, SupervisionEntityType.Document, document.Id, action, $"{verb} {Label(document)}",
                string.Join("\n", new[]
                {
                    document.Contract is { } contract ? $"العقد: {SupervisionContractSupport.Label(contract)}" : null,
                    document.Tender is { } tender ? $"عملية التعاقد: {SupervisionTenderRules.Label(tender)}" : null,
                    details
                }.Where(x => !string.IsNullOrEmpty(x))));

        // ════════════════════ الـ DTO ════════════════════

        /// <summary>تفاصيل صفحة من نوع واحد مع رؤوسها بترتيبها؛ وما حُذف بين القراءتين يُتجاوز</summary>
        public static List<T> Join<T>(IReadOnlyList<SupervisionDocumentDto> headers, IReadOnlyDictionary<int, T> details, Viewer viewer)
            where T : ISupervisionDocumentDetailDto
        {
            List<T> items = [];
            foreach (var header in headers)
            {
                if (!details.TryGetValue(header.Id, out var item)) continue;
                item.Document = Complete(header, viewer);
                items.Add(item);
            }
            return items;
        }

        /// <summary>ما تقرؤه قواعد دورة الوثيقة، من قاعدة البيانات كما هي الآن</summary>
        public async Task<SupervisionDocumentFacts> FactsAsync(SupervisionDocument document) =>
            FactsOf(await _service.GetDtoAsync(document.Id, 0) ?? throw NotFound(document.Kind),
                document.Kind == SupervisionDocumentKind.ChangeOrder ? await _changes.ProblemAsync(document) : null);

        private static SupervisionDocumentFacts FactsOf(SupervisionDocumentDto dto, string? changeProblem = null) => new((SupervisionDocumentKind)dto.Kind, (SupervisionDocumentStatus)dto.Status,
            dto.HasSignedScan, dto.ResultsEntered, dto.EffectiveDate, (SupervisionContractStatus?)dto.Contract?.Status, dto.Contract?.CommencementDate,
            dto.Contract?.ActualEndDate, dto.SignaturesCount - dto.SignedCount, dto.PaperSigners, dto.OpenFindings,
            dto.Tender is not { } tender ? null : new SupervisionTenderFacts((SupervisionTenderPath)tender.Path, (SupervisionTenderStatus)tender.Status,
                (SupervisionTenderPhase?)tender.Phase, tender.HasPrices, (SupervisionBidStatus?)tender.WinnerStatus, (SupervisionBidStatus?)tender.ReserveStatus,
                tender.AwardDeadline), changeProblem);

        /// <summary>الأسماء والأعلام (القائمة والتفاصيل)</summary>
        /// <param name="changeProblem">ما يمنع أمر تغيير الآن: يُحسب من بنود عقده، فللتفاصيل وحدها</param>
        public static SupervisionDocumentDto Complete(SupervisionDocumentDto dto, Viewer viewer, string? changeProblem = null)
        {
            var facts = FactsOf(dto, changeProblem);
            var (kind, status) = (facts.Kind, facts.Status);
            var permissions = SupervisionDocumentRules.PermissionsOf(kind);
            dto.KindName = SupervisionRules.Name(kind);
            dto.PaperCode = SupervisionDocumentRules.PaperCode(kind);
            dto.SourceName = SupervisionRules.Name((SupervisionDocumentSource)dto.Source);
            dto.StatusName = SupervisionRules.Name(status);
            dto.IsElectronic = SupervisionSigningRules.IsElectronic(kind);
            dto.NeedsScan = SupervisionDocumentRules.NeedsScan(kind, dto.PaperSigners);
            if (dto.Contract is { } contract)
            {
                contract.StatusName = SupervisionRules.Name((SupervisionContractStatus)contract.Status);
                contract.PlannedEndDate = SupervisionRules.PlannedEnd(contract.CommencementDate, contract.CurrentDurationDays);
            }

            if (dto.Tender is { } tender)
            {
                tender.PathName = SupervisionRules.Name((SupervisionTenderPath)tender.Path);
                tender.StatusName = SupervisionRules.Name((SupervisionTenderStatus)tender.Status);
                tender.PhaseName = tender.Phase is int phase ? SupervisionRules.Name((SupervisionTenderPhase)phase) : null;
                if (tender.Award is { } award) award.CurrencyName = SupervisionRules.Name((SupervisionCurrency)award.Currency);
            }

            var open = IsOpen(dto) && SupervisionRules.InScope(viewer, dto.BranchId);
            var editable = SupervisionDocumentRules.IsEditable(status);
            dto.CanEdit = editable && open && viewer.Has(permissions.Edit);
            dto.CanDelete = editable && open && dto.AttachmentsCount == 0 && viewer.Has(permissions.Delete);
            dto.CanAttach = status != SupervisionDocumentStatus.Cancelled && open
                && (viewer.Has(permissions.Edit) || SupervisionDocumentRules.IsOwnVisit(kind, dto.IsMine, viewer));

            dto.SubmitBlockedReason = dto.IsElectronic && editable ? SupervisionDocumentRules.SubmitProblem(facts) : null;
            dto.CanSubmit = dto.IsElectronic && dto.CanEdit && dto.SubmitBlockedReason == null;
            var archivable = status == (dto.IsElectronic ? SupervisionDocumentStatus.PendingSignatures : SupervisionDocumentStatus.Draft);
            dto.ArchiveBlockedReason = archivable ? SupervisionDocumentRules.ArchiveProblem(facts) : null;
            var archives = open && viewer.Has(SupervisionPermissions.ArchiveDocument) && viewer.Has(permissions.View);
            dto.CanArchive = archivable && archives && dto.ArchiveBlockedReason == null;
            var withdraws = status == SupervisionDocumentStatus.PendingSignatures && open && viewer.Has(permissions.Edit);
            dto.CanReturnToDraft = (archives || withdraws) && SupervisionDocumentRules.ReturnProblem(facts) == null;
            return dto;
        }

        /// <summary>مشروعها مفتوح، أو لا مشروع لها</summary>
        public static bool IsOpen(SupervisionDocumentDto dto) => dto.ProjectStatus is not int project || SupervisionRules.IsOpen((SupervisionProjectStatus)project);

        /// <summary>رأس الوثيقة كاملاً: من عليها وأعضاء لجنتها وتواقيعها وما ينقصها وتنبيهاتها</summary>
        public async Task<SupervisionDocumentDto> HeaderAsync(int id, Viewer viewer)
        {
            var dto = await _service.GetDtoAsync(id, viewer.Id) ?? throw NotFound();
            var kind = (SupervisionDocumentKind)dto.Kind;
            Complete(dto, viewer, kind == SupervisionDocumentKind.ChangeOrder ? await _changes.ProblemAsync((await _service.GetByIdAsync(id))!) : null);
            if (!dto.IsElectronic) dto.People = (await _service.GetPeopleAsync([id])).GetValueOrDefault(id) ?? [];
            else if (dto.SignaturesCount > 0) dto.Signatures = await _approvals.SignaturesAsync(dto, viewer);
            if (SupervisionDocumentRules.HasMembers(kind)) dto.Members = await MembersAsync(id, kind, dto.BranchId);
            if (dto.IsElectronic && dto.SubmitBlockedReason == null && SupervisionDocumentRules.IsEditable((SupervisionDocumentStatus)dto.Status))
            {
                dto.SubmitBlockedReason = SupervisionDocumentRules.ContentProblem(kind, await _service.GetContentAsync(id));
                dto.CanSubmit = dto.CanSubmit && dto.SubmitBlockedReason == null;
            }
            dto.Warnings = await WarningsAsync(dto);
            return dto;
        }

        /// <summary>رأسها بأسمائه وحده، بلا تواقيع ولا تنبيهات: وثيقة تُعرض داخل أخرى</summary>
        public async Task<SupervisionDocumentDto> SummaryAsync(int id, Viewer viewer) =>
            Complete(await _service.GetDtoAsync(id, viewer.Id) ?? throw NotFound(), viewer);

        /// <summary>أعضاء لجنة بأسماء أدوارهم، ومن منهم يوقّع محضرها في النظام (لجنة التنفيذ لا توقّع فيه شيئاً)</summary>
        public async Task<List<SupervisionCommitteeMemberDto>> MembersAsync(int documentId, SupervisionDocumentKind kind, int branchId)
        {
            var members = await _service.GetMembersAsync(documentId);
            var signing = kind == SupervisionDocumentKind.ExecutionCommittee ? null : await _approvals.SigningMembersAsync(members.Select(m => m.UserId), branchId);
            foreach (var member in members)
            {
                member.RoleName = SupervisionRules.Name((SupervisionCommitteeRole)member.Role);
                member.SignsElectronically = signing == null ? null : member.UserId is int id && signing.Contains(id);
            }
            return members;
        }

        /// <summary>تنبيهات لا تمنع: ورق حدث في الواقع يُؤرشف كما هو، وما لا يتسق منه يُذكر</summary>
        private async Task<List<string>> WarningsAsync(SupervisionDocumentDto dto)
        {
            List<string> warnings = [];
            var kind = (SupervisionDocumentKind)dto.Kind;
            if (SupervisionDocumentRules.IsOpeningCommittee(kind) && dto.ValidUntil < DateTime.Today)
                warnings.Add($"انتهت مدة عمل اللجنة في {dto.ValidUntil:yyyy/MM/dd} — تُشكَّل لجنة جديدة للجلسات القادمة");
            if (dto.Contract is not { } contract || dto.Status == (int)SupervisionDocumentStatus.Cancelled) return warnings;
            if (SupervisionDocumentRules.NeedsContract(kind) && contract.ContractDate is DateTime signed && dto.DocumentDate < signed)
                warnings.Add($"تاريخ الوثيقة قبل توقيع العقد ({signed:yyyy/MM/dd})");
            if (!SupervisionDocumentRules.IsGeneral(kind) && contract.Status == (int)SupervisionContractStatus.Terminated)
                warnings.Add("العقد مفسوخ");
            if (kind == SupervisionDocumentKind.Commencement)
            {
                if (contract.CertifiedDate is DateTime certified && dto.EffectiveDate < certified)
                    warnings.Add($"تاريخ المباشرة قبل تصديق العقد ({certified:yyyy/MM/dd})");
                if (dto.SiteHandoverDate > dto.EffectiveDate) warnings.Add("تاريخ تسليم الموقع بعد تاريخ المباشرة");
            }
            if (kind == SupervisionDocumentKind.EndOfWorks)
            {
                if (dto.EffectiveDate is DateTime ended && contract.PlannedEndDate is DateTime planned && ended > planned)
                    warnings.Add($"تأخر الانتهاء {SupervisionRules.DaysText((ended - planned).Days)} عن الإنجاز التعاقدي ({planned:yyyy/MM/dd})");
                if (await _service.CountOpenFindingsAsync(contract.Id) is > 0 and var open)
                    warnings.Add($"ملاحظات ما زالت مفتوحة على العقد: {open}");
            }
            return warnings;
        }
    }
}
